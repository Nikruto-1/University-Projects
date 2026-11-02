using DuckDB.NET.Data;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace LoanPortfolioEtl;

public sealed class Pipeline : IDisposable
{
    public readonly string Folder;
    readonly DuckDBConnection db;
    public readonly List<Issue> Issues = [];
    public readonly List<Quality> Quality = [];
    public readonly List<SourceInfo> Sources = [];
    public int IncomeImputed {get;private set;}
    public int ObligationsImputed {get;private set;}
    public double ElapsedMs {get;private set;}
    public DateOnly AsOf {get;private set;}
    public string Parquet => Path.Combine(Folder,"loan_portfolio_summary.parquet");
    public Pipeline(string folder)
    {
        Folder=Path.GetFullPath(folder); Directory.CreateDirectory(Folder);
        db=new DuckDBConnection("Data Source="+Path.Combine(Folder,"portfolio.duckdb")); db.Open();
        Execute("SET threads=2; SET memory_limit='256MB';");
    }
    public void Execute(string sql) { using var c=db.CreateCommand(); c.CommandText=sql; c.ExecuteNonQuery(); }
    public List<Dictionary<string,object?>> Query(string sql)
    {
        using var c=db.CreateCommand(); c.CommandText=sql; using var r=c.ExecuteReader();
        List<Dictionary<string,object?>> result=[];
        while(r.Read()) { Dictionary<string,object?> row=[]; for(int i=0;i<r.FieldCount;i++) row[r.GetName(i)] = r.IsDBNull(i)?null:r.GetValue(i) is DateTime date ? date.ToString("yyyy-MM-dd") : r.GetValue(i); result.Add(row); }
        return result;
    }
    public static string Literal(string text) => "'"+text.Replace("'","''")+"'";
    List<T> Read<T>(Dictionary<string,string> files,string table, Func<T,int> key, Func<T,bool> valid)
    {
        string file=table+".json";
        if(!files.TryGetValue(file,out var json)) throw new ArgumentException("Missing "+file);
        if(Encoding.UTF8.GetByteCount(json)>2_000_000) throw new ArgumentException(file+" exceeds 2 MB.");
        File.WriteAllText(Path.Combine(Folder,"source-"+file),json);
        Sources.Add(new(file,Encoding.UTF8.GetByteCount(json),Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)))));
        JsonDocument doc;
        try { doc=JsonDocument.Parse(json); } catch(JsonException) { throw new ArgumentException(file+": invalid JSON."); }
        using(doc)
        {
            if(doc.RootElement.ValueKind!=JsonValueKind.Array || doc.RootElement.GetArrayLength()>20000) throw new ArgumentException(file+": expected an array of at most 20,000 rows.");
            var seen=new HashSet<int>(); List<T> rows=[]; int n=0;
            foreach(var element in doc.RootElement.EnumerateArray())
            {
                n++; T? row;
                try { row=element.Deserialize<T>(Codec.Data); } catch(JsonException) { Issues.Add(new(table,n,"Invalid schema or type")); continue; }
                if(row is null || !valid(row)) { Issues.Add(new(table,n,"Invalid value or missing reference")); continue; }
                if(!seen.Add(key(row))) { Issues.Add(new(table,n,"Duplicate primary key (first valid row wins)")); continue; }
                rows.Add(row);
            }
            Quality.Add(new(table,n,rows.Count,n-rows.Count)); return rows;
        }
    }
    static decimal? Median(IEnumerable<decimal?> values)
    {
        var a=values.Where(x=>x.HasValue).Select(x=>x!.Value).Order().ToArray();
        return a.Length==0?null:a.Length%2==1?a[a.Length/2]:(a[a.Length/2-1]+a[a.Length/2])/2;
    }
    static bool Money(decimal value) => value>=0 && value<=1_000_000_000m && decimal.Round(value,2)==value;
    void Load<T>(string table, string schema, IEnumerable<T> rows)
    {
        var path=Path.Combine(Folder,"clean-"+table+".json"); File.WriteAllText(path,Codec.Encode(rows));
        Execute($"DROP TABLE IF EXISTS {table}; CREATE TABLE {table} ({schema});");
        // Explicit schema also supports empty arrays and columns that are entirely NULL.
        var columns=string.Join(",",System.Text.RegularExpressions.Regex.Split(schema,@",(?![^()]*\))").Select(x=>x.Trim()).Select(x=>{
            var parts=x.Split(' ',StringSplitOptions.RemoveEmptyEntries); return Literal(parts[0])+":"+Literal(parts[1]); }));
        Execute($"INSERT INTO {table} SELECT * FROM read_json({Literal(path)},format='array',columns={{{columns}}});");
    }
    public object Run(RunRequest input)
    {
        var clock=Stopwatch.StartNew();
        if(!DateOnly.TryParseExact(input.AsOf,"yyyy-MM-dd",out var asOf)) throw new ArgumentException("asOf must be yyyy-MM-dd.");
        if(input.Files is null || input.Files.Count!=5 || Codec.Tables.Any(t=>!input.Files.ContainsKey(t+".json"))) throw new ArgumentException("Provide exactly five named JSON files.");
        AsOf=asOf; Issues.Clear(); Quality.Clear(); Sources.Clear(); IncomeImputed=ObligationsImputed=0;
        var regions=Read<Region>(input.Files,"regions",x=>x.RegionId,x=>x.RegionId>0&&!string.IsNullOrWhiteSpace(x.Name)&&x.Name.Length<=80);
        var regionIds=regions.Select(x=>x.RegionId).ToHashSet();
        var clients=Read<Client>(input.Files,"clients",x=>x.ClientId,x=>x.ClientId>0&&regionIds.Contains(x.RegionId)&&(x.MonthlyIncome is null || Money(x.MonthlyIncome.Value))&&(x.MonthlyObligations is null || Money(x.MonthlyObligations.Value)));
        var globalIncome=Median(clients.Select(x=>x.MonthlyIncome)); var globalDebt=Median(clients.Select(x=>x.MonthlyObligations));
        var incomeBy=clients.GroupBy(x=>x.RegionId).ToDictionary(x=>x.Key,x=>Median(x.Select(c=>c.MonthlyIncome)));
        var debtBy=clients.GroupBy(x=>x.RegionId).ToDictionary(x=>x.Key,x=>Median(x.Select(c=>c.MonthlyObligations)));
        List<CleanClient> clean=[];
        foreach(var c in clients)
        {
            var income=c.MonthlyIncome??incomeBy[c.RegionId]??globalIncome; var debt=c.MonthlyObligations??debtBy[c.RegionId]??globalDebt;
            if(income is null || debt is null) { Issues.Add(new("clients",c.ClientId,"No regional or global median for solvency")); continue; }
            clean.Add(new(c.ClientId,c.RegionId,decimal.Round(income.Value,2,MidpointRounding.AwayFromZero),decimal.Round(debt.Value,2,MidpointRounding.AwayFromZero),c.MonthlyIncome is null,c.MonthlyObligations is null));
            if(c.MonthlyIncome is null) IncomeImputed++; if(c.MonthlyObligations is null) ObligationsImputed++;
        }
        var cq=Quality.Single(x=>x.Table=="clients"); Quality[Quality.IndexOf(cq)]=cq with {Loaded=clean.Count,Rejected=cq.Input-clean.Count};
        var clientIds=clean.Select(x=>x.ClientId).ToHashSet();
        var loans=Read<Loan>(input.Files,"loans",x=>x.LoanId,x=>x.LoanId>0&&clientIds.Contains(x.ClientId)&&x.Principal>0&&Money(x.Principal)&&x.TermMonths is >0 and <=600&&x.MonthlyPayment>0&&Money(x.MonthlyPayment)&&x.IssuedAt!=default&&x.IssuedAt<=asOf);
        var byLoan=loans.ToDictionary(x=>x.LoanId);
        var payments=Read<Payment>(input.Files,"payments",x=>x.PaymentId,x=>x.PaymentId>0&&byLoan.TryGetValue(x.LoanId,out var loan)&&x.DueDate>loan.IssuedAt&&x.AmountDue>0&&Money(x.AmountDue)&&Money(x.AmountPaid)&&x.AmountPaid<=x.AmountDue&&(x.AmountPaid==0?x.PaidAt is null:x.PaidAt is not null&&x.PaidAt!=default&&x.PaidAt>=loan.IssuedAt));
        var history=Read<History>(input.Files,"credit_history",x=>x.HistoryId,x=>x.HistoryId>0&&clientIds.Contains(x.ClientId)&&x.RecordedAt!=default&&x.RecordedAt<=asOf&&x.TotalPayments>=0&&x.LatePayments>=0&&x.LatePayments<=x.TotalPayments);
        Execute("BEGIN TRANSACTION;");
        try
        {
            Load("regions","region_id INTEGER PRIMARY KEY,name VARCHAR",regions);
            Load("clients","client_id INTEGER PRIMARY KEY,region_id INTEGER,monthly_income DECIMAL(18,2),monthly_obligations DECIMAL(18,2),income_imputed BOOLEAN,obligations_imputed BOOLEAN",clean);
            Load("loans","loan_id INTEGER PRIMARY KEY,client_id INTEGER,principal DECIMAL(18,2),term_months INTEGER,monthly_payment DECIMAL(18,2),issued_at DATE",loans);
            Load("payments","payment_id INTEGER PRIMARY KEY,loan_id INTEGER,due_date DATE,amount_due DECIMAL(18,2),amount_paid DECIMAL(18,2),paid_at DATE",payments);
            Load("credit_history","history_id INTEGER PRIMARY KEY,client_id INTEGER,recorded_at DATE,total_payments INTEGER,late_payments INTEGER",history);
            var date=Literal(asOf.ToString("yyyy-MM-dd"))+"::DATE";
            Execute($"""
            CREATE OR REPLACE TABLE loan_metrics AS
            WITH p AS (
              SELECT loan_id,
                SUM(CASE WHEN due_date < {date} THEN amount_due-CASE WHEN paid_at <= {date} THEN amount_paid ELSE 0 END ELSE 0 END)::DECIMAL(18,2) overdue_amount,
                MAX(CASE WHEN due_date < {date} AND amount_due > CASE WHEN paid_at <= {date} THEN amount_paid ELSE 0 END THEN date_diff('day',due_date,{date}) ELSE 0 END) overdue_days
              FROM payments GROUP BY loan_id
            ), active_debt AS (
              SELECT client_id,SUM(monthly_payment) debt FROM loans WHERE issued_at + term_months * INTERVAL '1 month' > {date} GROUP BY client_id
            ), latest AS (
              SELECT *,row_number() OVER(PARTITION BY client_id ORDER BY recorded_at DESC,history_id DESC) rn FROM credit_history
            ), scores AS (
              SELECT l.*,c.region_id,r.name region,c.income_imputed,c.obligations_imputed,
                COALESCE(p.overdue_amount,0)::DECIMAL(18,2) overdue_amount,COALESCE(p.overdue_days,0) overdue_days,
                h.history_id IS NULL history_missing,
                50 * CASE WHEN c.monthly_income=0 THEN CASE WHEN COALESCE(a.debt,0)+c.monthly_obligations>0 THEN 1 ELSE 0 END ELSE LEAST((COALESCE(a.debt,0)+c.monthly_obligations)/c.monthly_income,1) END
                +30*LEAST(COALESCE(p.overdue_days,0)/90.0,1)
                +20*CASE WHEN h.total_payments>0 THEN h.late_payments*1.0/h.total_payments ELSE 0.5 END risk_score
              FROM loans l JOIN clients c USING(client_id) JOIN regions r USING(region_id)
              LEFT JOIN p USING(loan_id) LEFT JOIN active_debt a USING(client_id) LEFT JOIN latest h ON h.client_id=l.client_id AND h.rn=1
            ) SELECT *,CASE WHEN risk_score<35 THEN 'low' WHEN risk_score<65 THEN 'medium' ELSE 'high' END risk_band FROM scores;
            CREATE OR REPLACE TABLE loan_portfolio_summary AS
              SELECT {date} as_of,region_id,region,COUNT(*)::INTEGER loan_count,COUNT(DISTINCT client_id)::INTEGER client_count,
                AVG(term_months) avg_term_months,SUM(principal)::DECIMAL(18,2) principal_amount,SUM(overdue_amount)::DECIMAL(18,2) overdue_amount,
                AVG(risk_score) avg_risk_score,COUNT(*) FILTER(WHERE risk_band='low')::INTEGER low_count,
                COUNT(*) FILTER(WHERE risk_band='medium')::INTEGER medium_count,COUNT(*) FILTER(WHERE risk_band='high')::INTEGER high_count
              FROM loan_metrics GROUP BY region_id,region ORDER BY region_id;
            """);
            Execute("COMMIT;");
        } catch { Execute("ROLLBACK;"); throw; }
        // Sorted columnar output, ZSTD compression and statistics enable projection/filter pushdown.
        Execute($"COPY (SELECT * FROM loan_portfolio_summary ORDER BY region_id) TO {Literal(Parquet)} (FORMAT PARQUET,COMPRESSION ZSTD,ROW_GROUP_SIZE 2048);");
        clock.Stop(); ElapsedMs=clock.Elapsed.TotalMilliseconds;
        var result=Result(); File.WriteAllText(Path.Combine(Folder,"result.json"),JsonSerializer.Serialize(result,Codec.Json));
        return result;
    }
    public object Result() => new {
        asOf=AsOf.ToString("yyyy-MM-dd"), mode="C# / DuckDB SQL — single-node ETL", currency="UAH", elapsedMs=ElapsedMs,
        incomeImputed=IncomeImputed,obligationsImputed=ObligationsImputed,quality=Quality,issues=Issues,sources=Sources,
        summary=Query("SELECT * FROM loan_portfolio_summary ORDER BY region_id"),
        totals=Query("SELECT COUNT(*)::INTEGER loan_count,COUNT(DISTINCT client_id)::INTEGER client_count,AVG(term_months) avg_term_months,COALESCE(SUM(overdue_amount),0) overdue_amount,AVG(risk_score) avg_risk_score,COUNT(*) FILTER(WHERE history_missing)::INTEGER history_missing FROM loan_metrics").Single(),
        loans=Query("SELECT loan_id,client_id,region,term_months,overdue_amount,overdue_days,ROUND(risk_score,2) risk_score,risk_band,income_imputed,history_missing FROM loan_metrics ORDER BY risk_score DESC,loan_id LIMIT 100"),
        parquet=new { bytes=new FileInfo(Parquet).Length, sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Parquet))), compression="ZSTD", rowGroupTarget=2048, metadata=Query($"SELECT DISTINCT row_group_id,row_group_num_rows,compression FROM parquet_metadata({Literal(Parquet)})"), schema=Query($"DESCRIBE SELECT * FROM read_parquet({Literal(Parquet)})") },
        olap=Olap("all"), duckdbVersion=Query("SELECT version() AS version").Single()["version"]
    };
    public object Olap(string region)
    {
        if(region!="all" && (!int.TryParse(region,out var id)||id<=0)) throw new ArgumentException("region must be all or a positive integer.");
        string sql=$"SELECT region,loan_count,ROUND(avg_term_months,2) avg_term_months,overdue_amount,ROUND(avg_risk_score,2) avg_risk_score,high_count FROM read_parquet({Literal(Parquet)})"+(region=="all"?"":" WHERE region_id="+int.Parse(region))+" ORDER BY overdue_amount DESC,region";
        var t=Stopwatch.StartNew();var rows=Query(sql);t.Stop();
        return new {sql,elapsedMs=t.Elapsed.TotalMilliseconds,rows,plan=Query("EXPLAIN "+sql)};
    }
    public void Dispose()=>db.Dispose();
}
