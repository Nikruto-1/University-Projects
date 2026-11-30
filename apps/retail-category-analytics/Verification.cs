using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
namespace RetailCategoryAnalytics;

public static class Verification
{
    public const string Catalog="""[{"product_id":"P1","category":"Books","name":"Book"},{"product_id":"P2","category":"Electronics","name":"Device"},{"product_id":"P3","category":"Books","name":"Other book"},{"product_id":"P4","category":"Office","name":"No sales"}]""";
    public static readonly string Fixture=InputData.Header+"\n"+string.Join('\n',new[]{
      "A,S1,P1,2,20.00,C1,2025-09-01T10:00:00Z","A,S1,P2,1,100.00,C1,2025-09-01T10:00:00Z",
      "B,S1,P1,1,15.00,C1,2025-09-01T11:00:00Z","C,S2,P2,3,210.00,C2,2025-09-02T10:00:00Z","D,S2,P1,1,25.00,C3,2025-09-03T10:00:00Z",
      "A,S1,P1,2,20.00,C1,2025-09-01T10:00:00Z","E,S1,UNKNOWN,1,2.00,C1,2025-09-01T10:00:00Z",
      "F,S1,P1,-1,2.00,C1,2025-09-01T10:00:00Z","A,S2,P3,1,12.00,C1,2025-09-02T10:00:00Z",
      "G,S1,P1,1,0.001,C1,2025-09-01T10:00:00Z","H,S1,P1,1,2.00,C1,2025-09-01T10:00:00","I,S1,P1"})+"\n";
    static decimal N(object? x)=>Convert.ToDecimal(x,CultureInfo.InvariantCulture);
    public static object Run()
    {
        string root=Path.Combine(Path.GetTempPath(),"retail-verify-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);List<string> checks=[];
        void Check(bool good,string text){if(!good)throw new InvalidOperationException("Verification failed: "+text);checks.Add(text);}
        void Reject(Action action,string text){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}Check(rejected,text);}
        string Next()=>Path.Combine(root,Guid.NewGuid().ToString("N"));
        try
        {
            var catalog=InputData.Catalog(Catalog);var batch=InputData.Read(Fixture,catalog);
            Check(batch.Sales.Length==5&&batch.InputRows==12&&batch.Issues.Length==7,"Five accepted rows and seven audited rejects from twelve fixture records");
            Check(batch.Issues.Select(x=>x.Code).Order().SequenceEqual(new[]{"duplicate","unknown_product","value","receipt_conflict","value","timestamp","columns"}.Order()),"Reject reasons distinguish duplicates, missing catalog keys, invalid values, conflicting receipts and schema errors");
            using(var engine=new RetailEngine(Next()))
            {
                var r=engine.Run(new(Fixture,Catalog));
                var books=r.Categories.Single(x=>(string?)x["category"]=="Books");var devices=r.Categories.Single(x=>(string?)x["category"]=="Electronics");
                Check(N(books["revenue"])==60&&N(devices["revenue"])==310,"Variant 9 JOIN returns independently hand-calculated category revenues 60 and 310");
                Check(N(books["units"])==4&&N(devices["units"])==4,"Category units use quantity rather than sales-line count");
                Check(N(books["unique_customers"])==2&&N(devices["unique_customers"])==2,"Category distinct customers are calculated from original rows");
                Check(N(books["receipts"])+N(devices["receipts"])==5,"A multi-category receipt can belong to multiple category counts");
                var summary=JsonSerializer.SerializeToElement(r.Summary,Codec.Json);
                Check(summary.GetProperty("receipts").GetInt32()==4&&summary.GetProperty("average_receipt_value").GetDecimal()==92.5m,"Average receipt 370/4 differs from average line 370/5");
                Check(r.Daily.Select(x=>N(x["revenue"])).SequenceEqual(new decimal[]{135,210,25}),"Daily revenue matches manual values 135, 210, 25");
                Check(r.DailyStores.Any(x=>(string?)x["store_id"]=="S2"&&N(x["rolling_7_rows_average"])==117.5m),"Window average uses existing daily rows per store");
                Check(r.TopProducts.Count==2&&N(r.TopProducts[0]["revenue"])==310,"Top products exclude catalog items without sales and sort by revenue");
                Check(engine.Number("SELECT COUNT(*) FROM retail.daily_store_product")==4,"Five lines aggregate into four daily/store/product groups");
                Check(engine.Number("SELECT COUNT(*) FROM read_parquet('"+Path.Combine(engine.Folder,"category_stats.parquet").Replace("'","''")+"')")==2,"Exported category Parquet is readable by the database");
                var parquet=Directory.GetFiles(Path.Combine(engine.Folder,"sales"),"*.parquet",SearchOption.AllDirectories);
                Check(parquet.Length==3&&parquet.All(x=>File.ReadAllBytes(x).Take(4).SequenceEqual("PAR1"u8.ToArray())),"Three date directories contain actual PAR1 Parquet files");
                string untouched=Path.Combine(engine.Folder,"sales","sales_date=2025-09-01","sales.parquet");string hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(untouched)));
                var refresh=InputData.Read(InputData.Header+"\nC,S2,P2,1,50.00,C2,2025-09-02T10:00:00Z\n",catalog);
                var update=engine.Refresh(refresh);
                Check(update.BeforeRevenue==370m&&update.AfterRevenue==210m&&update.BeforeRows==5&&update.AfterRows==5,"Replacing the day changes total revenue from 370 to 210 without appending duplicates");
                Check(update.RepeatedRefreshStable,"Repeating a daily snapshot produces identical rows");
                Check(hash==Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(untouched))),"Refreshing one day leaves the other partition byte-for-byte unchanged");
                Reject(()=>engine.Refresh(InputData.Read(InputData.Header+"\nA,S1,P1,1,1.00,C1,2025-09-04T10:00:00Z\n",catalog)),"Refresh cannot reuse a receipt ID from an untouched date");
                Reject(()=>engine.Refresh(batch),"Refresh refuses partial snapshots with rejected records");
            }
            using(var filtered=new RetailEngine(Next())){var r=filtered.Run(new(Fixture,Catalog,new("2025-09-01","2025-09-01","S1")));Check(r.Categories.Sum(x=>N(x["revenue"]))==135m,"Date and store filters apply before category grouping");}
            using(var empty=new RetailEngine(Next())){var r=empty.Run(new(Fixture,Catalog,new("2020-01-01","2020-01-02")));Check(r.Categories.Count==0&&r.Daily.Count==0,"An empty valid date range returns empty results");}
            using(var zero=new RetailEngine(Next())){var r=zero.Run(new(InputData.Header+"\nZ,S1,P1,1,0,C1,2025-09-01T10:00:00Z\n",Catalog));Check(N(r.Categories[0]["revenue_share_percent"])==0,"Free items yield finite zero revenue shares");}
            Check(InputData.Read(InputData.Header+"\nO,S1,P1,1,1.00,C1,2025-09-02T00:30:00+02:00\n",catalog).Sales.Single().SalesDate==new DateOnly(2025,9,1),"Timestamp offsets are normalized before date partitioning");
            Reject(()=>InputData.Catalog(Catalog.Replace("\"P4\"","\"P1\"")),"Duplicate catalog keys are rejected before a JOIN can multiply sales");
            Reject(()=>InputData.Catalog("not json"),"Malformed catalog JSON rejected");
            Reject(()=>InputData.Read("product,amount\nP1,1",catalog),"Unexpected CSV schema rejected");
            using(var bad=new RetailEngine(Next()))Reject(()=>bad.Run(new(Fixture,Catalog,new("2025-09-10","2025-09-01"))),"Reversed date range rejected");
            using(var bad=new RetailEngine(Next()))Reject(()=>bad.Run(new(Fixture,Catalog,new(Store:"S1'; DROP TABLE retail.products;--"))),"Unknown store containing SQL metacharacters is treated as data and rejected");
            var demo1=JsonSerializer.SerializeToElement(InputData.Demo(3,5),Codec.Json);var demo2=JsonSerializer.SerializeToElement(InputData.Demo(3,5),Codec.Json);
            Check(demo1.GetProperty("salesCsv").GetString()==demo2.GetProperty("salesCsv").GetString(),"Fixed-seed synthetic source is reproducible");
            using(var demo=new RetailEngine(Next())){var r=demo.Run(new(demo1.GetProperty("salesCsv").GetString()!,demo1.GetProperty("productsJson").GetString()!,RefreshCsv:demo1.GetProperty("refreshCsv").GetString()));Check(r.Refresh?.RepeatedRefreshStable==true&&r.Categories.Count>0,"Complete demo executes initial ingestion, refresh, JOIN, export and reconciliation");}
        }
        finally
        {
            var full=Path.GetFullPath(root);var temp=Path.GetFullPath(Path.GetTempPath());
            if(full.StartsWith(temp,StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(full).StartsWith("retail-verify-",StringComparison.Ordinal)&&Directory.Exists(full))Directory.Delete(full,true);
        }
        return new{passed=checks.Count,failed=0,checks,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription};
    }
}
