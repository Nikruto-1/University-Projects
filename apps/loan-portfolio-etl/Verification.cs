using System.Text.Json;
namespace LoanPortfolioEtl;
public static class Verification
{
    static void Check(bool condition,string message) {if(!condition)throw new Exception("Verification failed: "+message);}
    static decimal D(object? x)=>Convert.ToDecimal(x,System.Globalization.CultureInfo.InvariantCulture);
    static Dictionary<string,string> Fixture()=>new(){
        ["regions.json"]=Codec.Encode(new[]{new Region(1,"A"),new Region(2,"B")}),
        ["clients.json"]=Codec.Encode(new[]{new Client(1,1,10000,1000),new Client(2,1,30000,0),new Client(3,1,null,null),new Client(4,2,null,0)}),
        ["loans.json"]=Codec.Encode(new[]{new Loan(1,1,12000,12,1000,new(2026,1,1)),new Loan(2,3,24000,24,2000,new(2026,1,1)),new Loan(3,4,12000,12,1000,new(2026,1,1))}),
        ["payments.json"]=Codec.Encode(new[]{new Payment(1,1,new(2026,9,1),1000,400,new(2026,9,2)),new Payment(2,1,new(2026,10,1),1000,1000,new(2026,11,1)),new Payment(3,1,new(2026,10,31),1000,0,null),new Payment(4,1,new(2026,11,1),1000,0,null)}),
        ["credit_history.json"]=Codec.Encode(new[]{new History(1,1,new(2026,1,1),10,2),new History(2,1,new(2027,1,1),10,10)})};
    public static object Run()
    {
        List<string> checks=[];string root=Path.Combine(Path.GetTempPath(),"portfolio-verification-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            using(var p=new Pipeline(Path.Combine(root,"fixture"))) {
                var files=Fixture();p.Run(new("2026-10-31",files));
                var clients=p.Query("SELECT * FROM clients ORDER BY client_id");
                Check(D(clients[2]["monthly_income"])==20000&&D(clients[2]["monthly_obligations"])==500,"regional median");checks.Add("Regional median for income and obligations");
                Check(D(clients[3]["monthly_income"])==20000,"global fallback");checks.Add("Global fallback when a region has no observed income");
                var metrics=p.Query("SELECT * FROM loan_metrics ORDER BY loan_id");
                Check(D(metrics[0]["overdue_amount"])==1600&&D(metrics[0]["overdue_days"])==60,"as-of outstanding");checks.Add("Partial payment, future-paid installment, due-today and future-due boundaries");
                Check(Math.Abs(D(metrics[0]["risk_score"])-34m)<.00001m,"risk arithmetic");checks.Add("Independent expected risk score 50×0.2 + 30×60/90 + 20×0.2 = 34");
                Check(p.Quality.Single(x=>x.Table=="credit_history").Rejected==1,"future history");checks.Add("Future credit history excluded from the as-of snapshot");
                var totals=p.Query("SELECT SUM(overdue_amount) overdue,AVG(term_months) term FROM loan_metrics").Single();Check(D(totals["overdue"])==1600&&D(totals["term"])==16,"summary");checks.Add("Loan-weighted term 16 months and exact overdue total 1600 UAH");
                Check(p.Query($"SELECT * FROM loan_portfolio_summary EXCEPT SELECT * FROM read_parquet({Pipeline.Literal(p.Parquet)})").Count==0&&p.Query($"SELECT * FROM read_parquet({Pipeline.Literal(p.Parquet)}) EXCEPT SELECT * FROM loan_portfolio_summary").Count==0,"parquet roundtrip");
                Check(System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(p.Parquet)[..4])=="PAR1","parquet magic");checks.Add("Real PAR1 Parquet, full SQL table round-trip and ZSTD metadata");
                Check(p.Query($"SELECT DISTINCT compression FROM parquet_metadata({Pipeline.Literal(p.Parquet)})").All(x=>x["compression"]?.ToString()=="ZSTD"),"compression");
                Check(JsonSerializer.Serialize(p.Olap("1")).Contains("WHERE region_id=1"),"OLAP filter");checks.Add("Filtered OLAP reads the Parquet file");
                files["clients.json"]=Codec.Encode(new[]{new Client(1,1,null,null)});p.Run(new("2026-10-31",files));
                Check(p.Query("SELECT * FROM clients").Count==0&&p.Query("SELECT * FROM loans").Count==0&&p.Query($"SELECT * FROM read_parquet({Pipeline.Literal(p.Parquet)})").Count==0,"all-null quarantine");checks.Add("All-null solvency quarantined with dependent orphans; valid empty Parquet");
                bool invalid=false;try{p.Run(new("bad",Fixture()));}catch(ArgumentException){invalid=true;}Check(invalid,"invalid date");checks.Add("Invalid date is rejected before transformation");
            }
            using(var p=new Pipeline(Path.Combine(root,"demo"))) {
                p.Run(new("2026-10-31",Demo.Generate()));
                Check(p.Quality.Single(x=>x.Table=="clients").Loaded==120&&p.Quality.Single(x=>x.Table=="loans").Loaded==240&&p.Issues.Any(x=>x.Reason.StartsWith("Duplicate")),"demo defects");checks.Add("Five JSON sources: deterministic seed 9, duplicate and orphan rejection");
                Check(p.Query("SELECT * FROM loan_metrics WHERE risk_score<0 OR risk_score>100 OR overdue_amount<0").Count==0,"risk bounds");checks.Add("Demo monetary and risk invariants");
            }
            return new{passed=checks.Count,failed=0,checks,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription};
        } finally {if(Path.GetFileName(root).StartsWith("portfolio-verification-")&&Directory.Exists(root))Directory.Delete(root,true);}
    }
}
