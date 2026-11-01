using DuckDB.NET.Data;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
namespace SensorAnalytics;
public sealed class Analytics:IDisposable
{
    readonly DuckDBConnection db;
    public string Folder{get;}
    public static readonly string[] Outputs=["interval_averages","sensor_summary","correlation_summary"];
    public Analytics(string folder)
    {
        Folder=Path.GetFullPath(folder);Directory.CreateDirectory(Folder);db=new("Data Source="+Path.Combine(Folder,"sensors.duckdb"));db.Open();Execute("SET threads=2; SET memory_limit='192MB'; SET TimeZone='UTC';");
    }
    public static string Lit(string s)=>"'"+s.Replace("'","''")+"'";
    public void Execute(string sql){using var cmd=db.CreateCommand();cmd.CommandText=sql;cmd.ExecuteNonQuery();}
    public List<Dictionary<string,object?>> Query(string sql)
    {
        using var cmd=db.CreateCommand();cmd.CommandText=sql;using var reader=cmd.ExecuteReader();List<Dictionary<string,object?>> result=[];
        while(reader.Read()) {Dictionary<string,object?> row=[];for(int i=0;i<reader.FieldCount;i++){object? value=reader.IsDBNull(i)?null:reader.GetValue(i);if(value is double n&&!double.IsFinite(n))value=null;if(value is System.Numerics.BigInteger integer)value=checked((long)integer);row[reader.GetName(i)]=value;}result.Add(row);}return result;
    }
    public object Run(AnalyzeRequest request)
    {
        var timer=Stopwatch.StartNew();var settings=request.Parameters??new();settings.Validate();var data=Dataset.Read(request.Csv);
        File.WriteAllText(Path.Combine(Folder,"source.csv"),request.Csv.TrimStart('\uFEFF'));
        var clean=Path.Combine(Folder,"clean.json");File.WriteAllText(clean,JsonSerializer.Serialize(data.Rows,Codec.Data));
        static string N(double n)=>n.ToString("R",CultureInfo.InvariantCulture);
        var t0=N(settings.TemperatureMin);var t1=N(settings.TemperatureMax);var h0=N(settings.HumidityMin);var h1=N(settings.HumidityMax);var p0=N(settings.PressureMin);var p1=N(settings.PressureMax);var fraction=N(settings.BreachFraction);int seconds=settings.WindowMinutes*60;
        const string schema="{source_row:'INTEGER',sensor_id:'VARCHAR',temperature:'DOUBLE',humidity:'DOUBLE',pressure:'DOUBLE',timestamp:'TIMESTAMPTZ'}";
        Execute("BEGIN TRANSACTION;");
        try {
            Execute($"""
            CREATE OR REPLACE TABLE measurements AS
              SELECT * FROM read_json({Lit(clean)},format='array',columns={schema});
            CREATE OR REPLACE TABLE classified_measurements AS
              SELECT *,to_timestamp(floor(epoch(timestamp)/{seconds})*{seconds}) window_start,
                (temperature < {t0} OR temperature > {t1}) temperature_breach,
                (humidity < {h0} OR humidity > {h1}) humidity_breach,
                (pressure < {p0} OR pressure > {p1}) pressure_breach,
                (temperature < {t0} OR temperature > {t1} OR humidity < {h0} OR humidity > {h1} OR pressure < {p0} OR pressure > {p1}) breach
              FROM measurements;
            CREATE OR REPLACE TABLE interval_averages AS
              SELECT sensor_id,window_start,window_start + INTERVAL '{settings.WindowMinutes} minutes' window_end,
                COUNT(*)::INTEGER sample_count,AVG(temperature) avg_temperature,AVG(humidity) avg_humidity,AVG(pressure) avg_pressure,COUNT(*) FILTER(WHERE breach)::INTEGER breach_count
              FROM classified_measurements GROUP BY sensor_id,window_start ORDER BY window_start,sensor_id;
            CREATE OR REPLACE TABLE sensor_summary AS
              WITH summary AS (
                SELECT sensor_id,COUNT(*)::INTEGER sample_count,COUNT(*) FILTER(WHERE breach)::INTEGER breach_count,
                  COUNT(DISTINCT window_start)::INTEGER window_count,COUNT(DISTINCT window_start) FILTER(WHERE breach)::INTEGER breach_windows,
                  COUNT(*) FILTER(WHERE temperature_breach)::INTEGER temperature_breaches,COUNT(*) FILTER(WHERE humidity_breach)::INTEGER humidity_breaches,COUNT(*) FILTER(WHERE pressure_breach)::INTEGER pressure_breaches,
                  AVG(temperature) avg_temperature,AVG(humidity) avg_humidity,AVG(pressure) avg_pressure,
                  MIN(timestamp) first_timestamp,MAX(timestamp) last_timestamp
                FROM classified_measurements GROUP BY sensor_id
              ) SELECT *,breach_count*1.0/sample_count breach_fraction,
                sample_count>={settings.MinReadings} AND breach_count*1.0/sample_count>={fraction} AND breach_windows>={settings.MinBreachWindows} is_systematic
              FROM summary ORDER BY is_systematic DESC,sensor_id;
            CREATE OR REPLACE TABLE correlation_summary AS
              SELECT CASE WHEN GROUPING(sensor_id)=1 THEN NULL ELSE sensor_id END series_id,COUNT(*)::INTEGER sample_count,
                CASE WHEN COUNT(*)<2 OR STDDEV_POP(temperature)=0 OR STDDEV_POP(humidity)=0 THEN NULL ELSE corr(temperature,humidity) END pearson_r
              FROM measurements GROUP BY GROUPING SETS ((),(sensor_id)) ORDER BY series_id;
            COMMIT;
            """);
        } catch{Execute("ROLLBACK;");throw;}
        foreach(var output in Outputs)Execute($"COPY (SELECT * FROM {output}) TO {Lit(Path.Combine(Folder,output+".parquet"))} (FORMAT PARQUET, COMPRESSION ZSTD, ROW_GROUP_SIZE 2048);");
        timer.Stop();
        var intervals=Query("SELECT sensor_id,epoch(window_start)*1000 epoch_ms,avg_temperature,avg_humidity,avg_pressure,sample_count FROM interval_averages ORDER BY window_start,sensor_id");
        var series=intervals.GroupBy(r=>r["sensor_id"]!.ToString()!).Select(g=>{var a=g.ToArray();int count=Math.Min(120,a.Length);var selected=Enumerable.Range(0,count).Select(i=>a[count==1?0:(int)Math.Round(i*(a.Length-1.0)/(count-1))]);return new{sensorId=g.Key,totalWindows=a.Length,points=selected.Select(r=>new[]{Convert.ToDouble(r["epoch_ms"]),Convert.ToDouble(r["avg_temperature"]),Convert.ToDouble(r["avg_humidity"]),Convert.ToDouble(r["avg_pressure"]),Convert.ToDouble(r["sample_count"])}).ToArray()};}).ToArray();
        var files=Outputs.Select(name=>{var path=Path.Combine(Folder,name+".parquet");return new{name=name+".parquet",bytes=new FileInfo(path).Length,sha256=Codec.Hash(File.ReadAllBytes(path)),rows=Query($"SELECT COUNT(*)::INTEGER n FROM read_parquet({Lit(path)})").Single()["n"],metadata=Query($"SELECT DISTINCT row_group_id,row_group_num_rows,compression FROM parquet_metadata({Lit(path)})")};}).ToArray();
        var result=new{parameters=settings,elapsedMs=timer.Elapsed.TotalMilliseconds,source=new{sha256=data.Sha256,bytes=data.SourceBytes},quality=new{inputRows=data.InputRows,acceptedRows=data.Rows.Length,rejectedRows=data.Issues.Length,duplicateRows=data.DuplicateRows,invalidRows=data.InvalidRows},issues=data.Issues.Take(200),issueCount=data.Issues.Length,
            sensors=Query("SELECT * EXCLUDE(first_timestamp,last_timestamp),strftime(first_timestamp,'%Y-%m-%dT%H:%M:%SZ') first_timestamp,strftime(last_timestamp,'%Y-%m-%dT%H:%M:%SZ') last_timestamp FROM sensor_summary ORDER BY is_systematic DESC,sensor_id"),
            correlations=Query("SELECT * FROM correlation_summary"),windowCount=intervals.Count,
            windows=Query("SELECT sensor_id,strftime(window_start,'%Y-%m-%dT%H:%M:%SZ') window_start,strftime(window_end,'%Y-%m-%dT%H:%M:%SZ') window_end,sample_count,avg_temperature,avg_humidity,avg_pressure,breach_count FROM interval_averages ORDER BY window_start,sensor_id LIMIT 200"),
            series,files,duckdbVersion=Query("SELECT version() AS engine_version").Single()["engine_version"]};
        File.WriteAllText(Path.Combine(Folder,"analysis.json"),JsonSerializer.Serialize(result,Codec.Json));File.WriteAllText(Path.Combine(Folder,"quarantine.json"),JsonSerializer.Serialize(data.Issues,Codec.Json));return result;
    }
    public void Dispose()=>db.Dispose();
}
