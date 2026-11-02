using System.Text.Json;
namespace SensorAnalytics;
public static class Verification
{
    static void Check(bool condition,string message){if(!condition)throw new Exception("Verification failed: "+message);}
    static double Number(object? n)=>Convert.ToDouble(n,System.Globalization.CultureInfo.InvariantCulture);
    public static string Fixture=>"""
    sensor_id,temperature,humidity,pressure,timestamp
    A,20,40,1000,2026-10-31T00:00:00Z
    A,24,48,1000,2026-10-31T00:59:59Z
    A,22,44,1000,2026-10-31T01:00:00Z
    A,20,40,1000,2026-10-31T02:00:00+02:00
    A,999,40,1000,2026-10-31T03:00:00Z
    B,35,50,1000,2026-10-31T00:00:00Z
    B,35,50,1000,2026-10-31T01:00:00Z
    B,35,50,1000,2026-10-31T02:00:00Z
    B,35,50,1000,2026-10-31T03:00:00Z
    C,35,80,1000,2026-10-31T00:00:00Z
    """;
    public static object Run()
    {
        string root=Path.Combine(Path.GetTempPath(),"sensor-scope-verification-"+Guid.NewGuid().ToString("N"));List<string> checks=[];
        try{
            var data=Dataset.Read(Fixture);Check(data.Rows.Length==8&&data.DuplicateRows==1&&data.InvalidRows==1,"UTC duplicate and physical invalid");checks.Add("UTC normalization, first-valid duplicate policy and invalid physical readings");
            using(var engine=new Analytics(Path.Combine(root,"fixture"))){
                engine.Run(new(Fixture,new(MinReadings:3,MinBreachWindows:3)));
                var windows=engine.Query("SELECT * FROM interval_averages WHERE sensor_id='A' ORDER BY window_start");
                Check(windows.Count==2&&Number(windows[0]["sample_count"])==2&&Number(windows[0]["avg_temperature"])==22&&Number(windows[0]["avg_humidity"])==44,"half-open bucket");checks.Add("UTC half-open hour windows: 00:59:59 stays; 01:00:00 starts next; means 22 C / 44 percent");
                var sensors=engine.Query("SELECT * FROM sensor_summary ORDER BY sensor_id");Check((bool)sensors[1]["is_systematic"]!&&!(bool)sensors[0]["is_systematic"]!&&!(bool)sensors[2]["is_systematic"]!,"systematic versus sparse");checks.Add("Systematic breach requires fraction, minimum readings and distinct breached windows");
                Check(Number(sensors[1]["sample_count"])==4&&Number(sensors[1]["breach_count"])==4,"valid anomalies retained");checks.Add("Operational threshold breaches remain in the cleaned dataset");
                var cor=engine.Query("SELECT * FROM correlation_summary ORDER BY series_id");Check(Math.Abs(Number(cor.Single(r=>r["series_id"]?.ToString()=="A")["pearson_r"])-1)<1e-12,"correlation +1");checks.Add("Pearson +1 for independently known proportional data");
                Check(cor.Single(r=>r["series_id"]?.ToString()=="B")["pearson_r"] is null&&cor.Single(r=>r["series_id"]?.ToString()=="C")["pearson_r"] is null,"undefined correlation");checks.Add("Constant series and single observation have NULL correlation");
                foreach(var name in Analytics.Outputs){string path=Path.Combine(engine.Folder,name+".parquet");Check(engine.Query($"SELECT * FROM {name} EXCEPT SELECT * FROM read_parquet({Analytics.Lit(path)})").Count==0&&engine.Query($"SELECT * FROM read_parquet({Analytics.Lit(path)}) EXCEPT SELECT * FROM {name}").Count==0,"parquet roundtrip "+name);var bytes=File.ReadAllBytes(path);Check(System.Text.Encoding.ASCII.GetString(bytes[..4])=="PAR1"&&System.Text.Encoding.ASCII.GetString(bytes[^4..])=="PAR1","PAR1");Check(engine.Query($"SELECT DISTINCT compression FROM parquet_metadata({Analytics.Lit(path)})").All(x=>x["compression"]!.ToString()=="ZSTD"),"ZSTD");}
                checks.Add("All three genuine Parquet files: two-way SQL equality, PAR1 signatures and ZSTD metadata");
                var negative="sensor_id,temperature,humidity,pressure,timestamp\nN,20,60,1000,2026-10-31T00:00:00Z\nN,22,50,1000,2026-10-31T01:00:00Z\nN,24,40,1000,2026-10-31T02:00:00Z";engine.Run(new(negative));Check(Math.Abs(Number(engine.Query("SELECT pearson_r FROM correlation_summary WHERE series_id='N'").Single()["pearson_r"])+1)<1e-12,"correlation -1");checks.Add("Pearson -1 for independently known inverse data");
                engine.Run(new("sensor_id,temperature,humidity,pressure,timestamp\nX,NaN,50,1000,2026-10-31T00:00:00Z"));Check(engine.Query("SELECT * FROM sensor_summary").Count==0&&engine.Query("SELECT * FROM correlation_summary").Single()["pearson_r"] is null,"empty dataset");checks.Add("All-invalid input yields empty summaries, valid empty Parquet and undefined global correlation");
            }
            bool rejected=false;try{new Parameters(TemperatureMin:40,TemperatureMax:20).Validate();}catch(ArgumentException){rejected=true;}Check(rejected,"invalid bounds");checks.Add("Invalid bounds rejected before SQL");
            var boundary=Dataset.Read("sensor_id,temperature,humidity,pressure,timestamp\nX,18,30,980,2026-10-31T00:00:00Z\nX,30,70,1040,2026-10-31T01:00:00Z");Check(boundary.Rows.Length==2,"inclusive boundaries");checks.Add("Inclusive operational bounds and strict physical validation");
            using(var engine=new Analytics(Path.Combine(root,"demo"))){
                var demo=Dataset.Read(Dataset.Demo());Check(demo.Rows.Length==8642&&demo.InputRows==8650&&demo.Issues.Length==8,"demo counts");
                engine.Run(new(Dataset.Demo()));var flagged=engine.Query("SELECT sensor_id FROM sensor_summary WHERE is_systematic ORDER BY sensor_id").Select(x=>x["sensor_id"]!.ToString()).ToArray();
                Check(flagged.SequenceEqual(new[]{"S02","S03","S04"}),"known systematic sensors");checks.Add("Seed 9 demo: 8642 clean rows, eight rejected and exactly S02/S03/S04 flagged");
                engine.Run(new("sensor_id,temperature,humidity,pressure,timestamp\nX,18,30,980,2026-10-31T00:00:00Z\nX,30,70,1040,2026-10-31T01:00:00Z"));
                Check(Number(engine.Query("SELECT SUM(breach_count) n FROM sensor_summary").Single()["n"])==0,"threshold equality");
            }
            var wc=JsonSerializer.SerializeToElement(WordCount.Run(new("Дані дані\nIoT сенсор IoT\nдані",4)),Codec.Json);
            Check(wc.GetProperty("tokenCount").GetInt64()==6&&wc.GetProperty("distinctWords").GetInt32()==3&&wc.GetProperty("counts")[0].GetProperty("count").GetInt64()==3,"word count");
            Check(WordCount.Combine(WordCount.Map("Й и\u0306"))["й"]==2,"Unicode NFC");checks.Add("Unicode NFC and case-insensitive Map/Combine/Reduce with six known tokens");
            var one=JsonSerializer.SerializeToElement(WordCount.Run(new("Дані дані\nIoT сенсор IoT\nдані",1)),Codec.Json);var eight=JsonSerializer.SerializeToElement(WordCount.Run(new("Дані дані\nIoT сенсор IoT\nдані",8)),Codec.Json);
            Check(one.GetProperty("counts").GetRawText()==eight.GetProperty("counts").GetRawText(),"logical partition equality");checks.Add("Identical final word counts for one and eight logical partitions");
            bool badHeader=false;try{Dataset.Read("sensor_id,temperature\nX,20");}catch(ArgumentException){badHeader=true;}Check(badHeader,"CSV schema");checks.Add("Incomplete CSV schema rejected");
        }finally{if(Path.GetFileName(root).StartsWith("sensor-scope-verification-")&&Directory.Exists(root))Directory.Delete(root,true);}
        return new{passed=checks.Count,failed=0,checks,runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription};
    }
}
