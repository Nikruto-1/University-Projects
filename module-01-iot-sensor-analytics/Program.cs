using System.IO.Compression;
using System.Text.Json;
namespace SensorAnalytics;
public static class Program
{
    static string? Value(string[] args,string key){int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
    public static async Task<int> Main(string[] args)
    {
        try {
            var command=args.FirstOrDefault()??"serve";
            if(command=="generate"){string path=Path.GetFullPath(Value(args,"--output")??"data/sensors.csv");Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,Dataset.Demo());Console.WriteLine("Synthetic seed-9 CSV: "+path);return 0;}
            if(command=="verify"){var result=Verification.Run();string path=Path.GetFullPath(Value(args,"--output")??"verification.json");Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,JsonSerializer.Serialize(result,Codec.Json));Console.WriteLine(JsonSerializer.Serialize(result,Codec.Json));return 0;}
            if(command=="wordcount"){var text=Value(args,"--input") is {} path?File.ReadAllText(path):"Дані сенсорів — дані для аналізу. IoT, IoT і дані.";var result=WordCount.Run(new(text,int.Parse(Value(args,"--partitions")??"4")));Console.WriteLine(JsonSerializer.Serialize(result,Codec.Json));return 0;}
            if(command=="analyze"){
                var csv=File.ReadAllText(Value(args,"--input")??"data/sensors.csv");var output=Path.GetFullPath(Value(args,"--output")??Path.Combine("results",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
                if(Directory.Exists(output)&&Directory.EnumerateFileSystemEntries(output).Any())throw new ArgumentException("Choose a new or empty output directory.");
                var parameters=Value(args,"--parameters") is {} settingsFile?JsonSerializer.Deserialize<Parameters>(File.ReadAllText(settingsFile),Codec.Json)??new():new Parameters();
                using var engine=new Analytics(output);Console.WriteLine(JsonSerializer.Serialize(engine.Run(new(csv,parameters)),Codec.Json));return 0;
            }
            if(command!="serve")throw new ArgumentException("Commands: serve, generate, analyze, wordcount, verify.");
            var builder=WebApplication.CreateBuilder();builder.WebHost.ConfigureKestrel(x=>x.Limits.MaxRequestBodySize=3_000_000);
            if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5067");
            var app=builder.Build();app.UsePathBase(Environment.GetEnvironmentVariable("SENSOR_PATH_BASE")??"/apps/iot-sensor-analytics");
            app.Use(async(ctx,next)=>{try{await next();}catch(ArgumentException ex){ctx.Response.StatusCode=400;await ctx.Response.WriteAsJsonAsync(new{error=ex.Message});}catch(BadHttpRequestException ex){ctx.Response.StatusCode=ex.StatusCode;await ctx.Response.WriteAsJsonAsync(new{error="Invalid request body."});}catch(Exception ex){Console.Error.WriteLine(ex);ctx.Response.StatusCode=500;await ctx.Response.WriteAsJsonAsync(new{error="Sensor analysis failed. See the server log."});}});
            app.UseDefaultFiles();app.UseStaticFiles();app.UseRouting();MapEndpoints(app);await app.RunAsync();return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    public static void MapEndpoints(WebApplication app,string prefix="",string? staticRoot=null,string? evidenceRoot=null)
    {
        var routes=app.MapGroup(prefix);var gate=new SemaphoreSlim(1,1);
        if(staticRoot is not null){routes.MapGet("/",()=>Results.File(Path.Combine(staticRoot,"index.html"),"text/html"));routes.MapGet("/app.js",()=>Results.File(Path.Combine(staticRoot,"app.js"),"text/javascript"));routes.MapGet("/style.css",()=>Results.File(Path.Combine(staticRoot,"style.css"),"text/css"));}
        routes.MapGet("/api/health",()=>new{status="ok",application="Sensor Scope",runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription});
        routes.MapGet("/api/demo",()=>new{csv=Dataset.Demo(),seed=9,provenance="Synthetic training telemetry; UTC; not readings from real devices.",defaults=new Parameters()});
        routes.MapGet("/api/verification",()=>Results.File(Path.Combine(evidenceRoot??Path.Combine(AppContext.BaseDirectory,"evidence"),"verification.json"),"application/json"));
        routes.MapPost("/api/wordcount",(WordRequest input)=>WordCount.Run(input));
        routes.MapPost("/api/analyze",async(AnalyzeRequest input,HttpContext context)=>{
            if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="An analysis is running. Please retry."},statusCode:429);
            string root=Path.Combine(Path.GetTempPath(),"sensor-scope-runs"),folder=Path.Combine(root,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            try {
                return await Task.Run<IResult>(()=>{
                    object result;using(var engine=new Analytics(folder)){result=engine.Run(input);}
                    using var buffer=new MemoryStream();using(var archive=new ZipArchive(buffer,ZipArchiveMode.Create,true))foreach(var file in Directory.EnumerateFiles(folder)){if(file.EndsWith(".wal",StringComparison.Ordinal))continue;archive.CreateEntryFromFile(file,Path.GetFileName(file),CompressionLevel.SmallestSize);}
                    return Results.Json(new{result,archiveBase64=Convert.ToBase64String(buffer.ToArray())});
                },context.RequestAborted);
            }finally{if(Path.GetDirectoryName(Path.GetFullPath(folder))==Path.GetFullPath(root)&&Directory.Exists(folder))Directory.Delete(folder,true);gate.Release();}
        });
    }
}
