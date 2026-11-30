using DuckDB.NET.Data;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace RetailCategoryAnalytics;

public sealed class RetailEngine : IDisposable
{
    public string Folder {get;}
    readonly DuckDBConnection db;
    public List<string> Sql {get;}=[];
    public RetailEngine(string folder)
    {
        Folder=Path.GetFullPath(folder);Directory.CreateDirectory(Folder);
        db=new DuckDBConnection("Data Source="+Path.Combine(Folder,"retail-analytics.duckdb"));db.Open();
        Execute("SET threads=2; SET memory_limit='256MB'; CREATE SCHEMA IF NOT EXISTS retail;");
    }
    public static string Literal(string text)=>"'"+text.Replace("'","''")+"'";
    public void Execute(string sql){using var c=db.CreateCommand();c.CommandText=sql;c.ExecuteNonQuery();Sql.Add(sql);}
    public List<Dictionary<string,object?>> Query(string sql)
    {
        using var c=db.CreateCommand();c.CommandText=sql;using var r=c.ExecuteReader();List<Dictionary<string,object?>> result=[];
        while(r.Read()){Dictionary<string,object?> row=[];for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i) switch{DateTime d=>d.ToString("yyyy-MM-ddTHH:mm:ss",CultureInfo.InvariantCulture),DateOnly d=>d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),System.Numerics.BigInteger n=>checked((long)n),double n when !double.IsFinite(n)=>null,var v=>v};result.Add(row);}
        return result;
    }
    public decimal Number(string sql)=>Convert.ToDecimal(Query(sql).Single().Values.Single(),CultureInfo.InvariantCulture);
    void LoadSales(string table,Sale[] rows,string filename)
    {
        string path=Path.Combine(Folder,filename);File.WriteAllText(path,JsonSerializer.Serialize(rows,Codec.Input));
        Execute($"CREATE OR REPLACE TABLE {table} (transaction_id VARCHAR,store_id VARCHAR,product_id VARCHAR,quantity INTEGER,amount DECIMAL(18,2),customer_id VARCHAR,event_ts TIMESTAMP,sales_date DATE);");
        if(rows.Length>0)Execute($"INSERT INTO {table} SELECT * FROM read_json({Literal(path)},format='array',columns={{transaction_id:'VARCHAR',store_id:'VARCHAR',product_id:'VARCHAR',quantity:'INTEGER',amount:'DECIMAL(18,2)',customer_id:'VARCHAR',event_ts:'TIMESTAMP',sales_date:'DATE'}});");
    }
    void WritePartitions(IEnumerable<DateOnly> dates)
    {
        foreach(var date in dates.Distinct().Order())
        {
            var day=date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
            string directory=Path.Combine(Folder,"sales", "sales_date="+day);Directory.CreateDirectory(directory);
            string target=Path.Combine(directory,"sales.parquet");
            Execute($"COPY (SELECT * EXCLUDE(sales_date) FROM retail.source_sales WHERE sales_date=DATE {Literal(day)} ORDER BY transaction_id,product_id) TO {Literal(target)} (FORMAT PARQUET,COMPRESSION ZSTD);");
        }
        Execute($"CREATE OR REPLACE VIEW retail.sales AS SELECT * FROM read_parquet({Literal(Path.Combine(Folder,"sales","sales_date=*","sales.parquet"))},hive_partitioning=true);");
    }
    public void Initialize(InputBatch input)
    {
        if(input.Sales.Length==0)throw new ArgumentException("No valid sales remain after cleaning.");
        var path=Path.Combine(Folder,"clean-products.json");File.WriteAllText(path,JsonSerializer.Serialize(input.Products,Codec.Input));
        Execute("CREATE OR REPLACE TABLE retail.products(product_id VARCHAR PRIMARY KEY,category VARCHAR NOT NULL,name VARCHAR NOT NULL);");
        Execute($"INSERT INTO retail.products SELECT * FROM read_json({Literal(path)},format='array',columns={{product_id:'VARCHAR',category:'VARCHAR',name:'VARCHAR'}});");
        LoadSales("retail.source_sales",input.Sales,"clean-sales.json");WritePartitions(input.Sales.Select(x=>x.SalesDate));
    }
    public RefreshSummary Refresh(InputBatch input)
    {
        if(input.Issues.Length>0||input.Sales.Length==0)throw new ArgumentException("Refresh must be a complete valid daily snapshot: empty or rejected records are not allowed.");
        var dates=input.Sales.Select(x=>x.SalesDate).Distinct().Order().ToArray();
        string days=string.Join(',',dates.Select(x=>"DATE "+Literal(x.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))));
        LoadSales("retail.refresh_sales",input.Sales,"clean-refresh.json");
        if(Number($"SELECT COUNT(*) FROM retail.source_sales s JOIN retail.refresh_sales r USING(transaction_id) WHERE s.sales_date NOT IN ({days})")>0)throw new ArgumentException("A refresh receipt already exists in another date partition.");
        int before=(int)Number("SELECT COUNT(*) FROM retail.sales");decimal revenue=Number("SELECT COALESCE(SUM(amount),0) FROM retail.sales");
        void Apply(){Execute("BEGIN TRANSACTION;");try{Execute($"DELETE FROM retail.source_sales WHERE sales_date IN ({days}); INSERT INTO retail.source_sales SELECT * FROM retail.refresh_sales; COMMIT;");}catch{Execute("ROLLBACK;");throw;}WritePartitions(dates);}
        Apply();int after=(int)Number("SELECT COUNT(*) FROM retail.sales");decimal total=Number("SELECT COALESCE(SUM(amount),0) FROM retail.sales");
        string signature=Codec.Encode(Query("SELECT * FROM retail.sales ORDER BY transaction_id,product_id"));Apply();
        bool stable=signature==Codec.Encode(Query("SELECT * FROM retail.sales ORDER BY transaction_id,product_id"));
        if(!stable)throw new InvalidOperationException("Repeated replacement changed the result.");
        return new(dates.Select(x=>x.ToString("yyyy-MM-dd")).ToArray(),before,after,revenue,total,stable);
    }
    static DateOnly? Date(string? text,string name)
    {
        if(string.IsNullOrEmpty(text))return null;
        if(!DateOnly.TryParseExact(text,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var value))throw new ArgumentException(name+" must be yyyy-MM-dd.");return value;
    }
    public RunResult Run(RunRequest input)
    {
        if(input is null)throw new ArgumentException("Provide a request body.");
        var watch=Stopwatch.StartNew();var products=InputData.Catalog(input.ProductsJson);var batch=InputData.Read(input.SalesCsv,products);Initialize(batch);
        RefreshSummary? refresh=null;
        if(!string.IsNullOrWhiteSpace(input.RefreshCsv))refresh=Refresh(InputData.Read(input.RefreshCsv,products,"refresh.csv"));
        var p=input.Parameters??new();var from=Date(p.From,"from");var to=Date(p.To,"to");if(from>to)throw new ArgumentException("from must not be later than to.");
        if(!string.IsNullOrEmpty(p.Store)&&Number("SELECT COUNT(*) FROM retail.sales WHERE store_id="+Literal(p.Store))==0)throw new ArgumentException("Unknown store filter.");
        string where="TRUE";
        if(from.HasValue)where+=" AND s.sales_date >= DATE "+Literal(from.Value.ToString("yyyy-MM-dd"));
        if(to.HasValue)where+=" AND s.sales_date <= DATE "+Literal(to.Value.ToString("yyyy-MM-dd"));
        if(!string.IsNullOrEmpty(p.Store))where+=" AND s.store_id="+Literal(p.Store);
        Execute($"CREATE OR REPLACE VIEW retail.selected_sales AS SELECT s.* FROM retail.sales s WHERE {where};");
        Execute("""
        CREATE OR REPLACE TABLE retail.category_stats AS
        SELECT p.category,COUNT(*) sales_lines,COUNT(DISTINCT s.product_id) sold_products,
          SUM(s.quantity)::BIGINT units,SUM(s.amount)::DECIMAL(18,2) revenue,
          COUNT(DISTINCT s.transaction_id) receipts,COUNT(DISTINCT s.customer_id) unique_customers,
          ROUND(SUM(s.amount)/COUNT(DISTINCT s.transaction_id),2) average_category_amount_per_receipt
        FROM retail.selected_sales s JOIN retail.products p ON s.product_id=p.product_id
        GROUP BY p.category;
        CREATE OR REPLACE TABLE retail.daily_store_product AS
        SELECT sales_date,store_id,product_id,SUM(quantity)::BIGINT total_quantity,
          SUM(amount)::DECIMAL(18,2) total_amount,COUNT(DISTINCT customer_id) unique_customers
        FROM retail.sales GROUP BY sales_date,store_id,product_id;
        CREATE OR REPLACE TABLE retail.daily_store_sales AS
        SELECT sales_date,store_id,SUM(amount)::DECIMAL(18,2) daily_sales,
          COUNT(DISTINCT transaction_id) receipts,COUNT(DISTINCT customer_id) unique_customers
        FROM retail.selected_sales GROUP BY sales_date,store_id;
        """);
        var categories=Query("SELECT *, CASE WHEN SUM(revenue) OVER()=0 THEN 0 ELSE ROUND(100.0*revenue/SUM(revenue) OVER(),2) END revenue_share_percent FROM retail.category_stats ORDER BY revenue DESC,category");
        var daily=Query("SELECT sales_date,SUM(amount)::DECIMAL(18,2) revenue,COUNT(DISTINCT transaction_id) receipts,COUNT(DISTINCT customer_id) unique_customers FROM retail.selected_sales GROUP BY sales_date ORDER BY sales_date");
        var dailyProducts=Query("SELECT * FROM retail.daily_store_product ORDER BY sales_date,store_id,product_id");
        var top=Query("SELECT s.product_id,p.name,p.category,SUM(s.quantity)::BIGINT units,SUM(s.amount)::DECIMAL(18,2) revenue FROM retail.selected_sales s JOIN retail.products p USING(product_id) GROUP BY s.product_id,p.name,p.category ORDER BY revenue DESC,s.product_id LIMIT 10");
        var stores=Query("SELECT store_id,SUM(amount)::DECIMAL(18,2) revenue,SUM(quantity)::BIGINT units,COUNT(DISTINCT transaction_id) receipts,COUNT(DISTINCT customer_id) unique_customers,ROUND(SUM(amount)/COUNT(DISTINCT transaction_id),2) average_receipt_value FROM retail.selected_sales GROUP BY store_id ORDER BY revenue DESC,store_id");
        var dailyStores=Query("SELECT *,ROUND(AVG(daily_sales) OVER(PARTITION BY store_id ORDER BY sales_date ROWS BETWEEN 6 PRECEDING AND CURRENT ROW),2) rolling_7_rows_average FROM retail.daily_store_sales ORDER BY store_id,sales_date");
        var selected=Query("SELECT COUNT(*) sales_lines,COUNT(DISTINCT transaction_id) receipts,COUNT(DISTINCT customer_id) customers,COUNT(DISTINCT store_id) stores,COALESCE(SUM(quantity),0)::BIGINT units,COALESCE(SUM(amount),0)::DECIMAL(18,2) revenue,ROUND(COALESCE(SUM(amount)/NULLIF(COUNT(DISTINCT transaction_id),0),0),2) average_receipt_value,MIN(sales_date) from_date,MAX(sales_date) to_date FROM retail.selected_sales").Single();
        decimal rawRevenue=Number("SELECT COALESCE(SUM(amount),0) FROM retail.selected_sales");
        bool reconciled=rawRevenue==Number("SELECT COALESCE(SUM(revenue),0) FROM retail.category_stats");
        bool countBalanced=batch.InputRows==batch.Sales.Length+batch.Issues.Length;
        bool roundtrip=Number("SELECT COUNT(*) FROM ((SELECT * FROM retail.source_sales EXCEPT ALL SELECT * FROM retail.sales) UNION ALL (SELECT * FROM retail.sales EXCEPT ALL SELECT * FROM retail.source_sales))")==0;
        bool joined=Number("SELECT COUNT(*) FROM retail.selected_sales")==Number("SELECT COUNT(*) FROM retail.selected_sales JOIN retail.products USING(product_id)");
        if(!(reconciled&&countBalanced&&roundtrip&&joined))throw new InvalidOperationException("Data reconciliation failed.");
        Execute($"COPY retail.category_stats TO {Literal(Path.Combine(Folder,"category_stats.parquet"))} (FORMAT PARQUET,COMPRESSION ZSTD);");
        Execute($"COPY retail.daily_store_product TO {Literal(Path.Combine(Folder,"daily_store_product.parquet"))} (FORMAT PARQUET,COMPRESSION ZSTD);");
        WriteCsv("category_stats.csv",categories);WriteCsv("daily_sales.csv",daily);WriteCsv("top_products.csv",top);WriteCsv("store_summary.csv",stores);
        File.WriteAllText(Path.Combine(Folder,"issues.json"),Codec.Encode(batch.Issues));File.WriteAllText(Path.Combine(Folder,"executed.sql"),string.Join("\n\n",Sql));
        var validation=new{rowAccounting=countBalanced,parquetRoundTrip=roundtrip,joinCardinality=joined,categoryRevenueReconciled=reconciled,selectedRevenue=rawRevenue};
        var quality=new{inputRecords=batch.InputRows,acceptedRecords=batch.Sales.Length,rejectedRecords=batch.Issues.Length,
            reasons=batch.Issues.GroupBy(x=>x.Code).Select(g=>new{code=g.Key,count=g.Count()}).ToArray(),catalogProducts=products.Length,
            activeRows=(int)Number("SELECT COUNT(*) FROM retail.sales"),partitionCount=Number("SELECT COUNT(DISTINCT sales_date) FROM retail.sales"),
            availableStores=Query("SELECT DISTINCT store_id FROM retail.sales ORDER BY store_id").Select(x=>x["store_id"]?.ToString()).ToArray()};
        object[] steps=[new{id="ingest",description="Parse CSV and catalog JSON; audit rejected records",rows=batch.Sales.Length},
          new{id="partition",description="Write ZSTD Parquet to sales_date=YYYY-MM-DD directories; read it through a Hive-partitioned view",rows=(int)Number("SELECT COUNT(*) FROM retail.sales")},
          new{id="aggregate",description="Compute daily/store/product totals, top products and window aggregates",rows=dailyProducts.Count},
          new{id="join",description="Join product catalog and aggregate category statistics (variant 9)",rows=categories.Count},
          new{id="validate",description="Reconcile row accounting, exact revenue, JOIN cardinality and full Parquet round trip",rows=4}];
        watch.Stop();
        var files=Directory.EnumerateFiles(Folder,"*",SearchOption.AllDirectories).Where(x=>!x.EndsWith(".wal",StringComparison.Ordinal)&&!x.EndsWith(".duckdb",StringComparison.Ordinal))
            .Select(x=>new FileInfoResult(Path.GetRelativePath(Folder,x).Replace('\\','/'),new FileInfo(x).Length,Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(x))))).OrderBy(x=>x.Path).ToArray();
        return new(selected,quality,categories,daily,dailyProducts,top,stores,dailyStores,batch.Issues,refresh,validation,files,steps,Sql.ToArray(),watch.Elapsed.TotalMilliseconds);
    }
    void WriteCsv(string name,List<Dictionary<string,object?>> rows)
    {
        string Q(object? value){string text=Convert.ToString(value,CultureInfo.InvariantCulture)??"";if(text.Length>0&&"=+-@\t\r".Contains(text[0]))text="'"+text;return "\""+text.Replace("\"","\"\"")+"\"";}
        if(rows.Count==0){File.WriteAllText(Path.Combine(Folder,name),"");return;}
        File.WriteAllText(Path.Combine(Folder,name),string.Join(',',rows[0].Keys.Select(Q))+"\n"+string.Join('\n',rows.Select(row=>string.Join(',',row.Values.Select(Q))))+"\n",new UTF8Encoding(true));
    }
    public void Dispose()=>db.Dispose();
}
