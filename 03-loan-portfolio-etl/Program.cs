using System.IO.Compression;
using System.Text.Json;
namespace LoanPortfolioEtl;
public static class Program
{
    static string? Value(string[] args,string key) { int i=Array.IndexOf(args,key); return i>=0&&i+1<args.Length?args[i+1]:null; }
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var command=args.FirstOrDefault()??"serve";
            if(command=="generate") {
                var folder=Path.GetFullPath(Value(args,"--data")??"data");Directory.CreateDirectory(folder);
                foreach(var (name,text) in Demo.Generate()) File.WriteAllText(Path.Combine(folder,name),text);
                Console.WriteLine("Five synthetic JSON files created: "+folder); return 0;
            }
            if(command=="verify") {
                var output=Value(args,"--output")??"verification.json";var result=Verification.Run();
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);File.WriteAllText(output,JsonSerializer.Serialize(result,Codec.Json));Console.WriteLine(JsonSerializer.Serialize(result,Codec.Json));return 0;
            }
            if(command=="run") {
                var data=Path.GetFullPath(Value(args,"--data")??"data");var folder=Path.GetFullPath(Value(args,"--output")??Path.Combine("results",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
                // Each run owns its output: never overwrite a previous database or source folder.
                if(Directory.Exists(folder)&&Directory.EnumerateFileSystemEntries(folder).Any()) throw new ArgumentException("Output directory must be new or empty.");
                using var pipeline=new Pipeline(folder); var result=pipeline.Run(new(Value(args,"--as-of")??"2026-10-31",Codec.Tables.ToDictionary(t=>t+".json",t=>File.ReadAllText(Path.Combine(data,t+".json")))));
                Console.WriteLine(JsonSerializer.Serialize(result,Codec.Json));return 0;
            }
            if(command!="serve") throw new ArgumentException("Commands: serve, generate, run, verify.");
            var builder=WebApplication.CreateBuilder();
            builder.WebHost.ConfigureKestrel(x=>x.Limits.MaxRequestBodySize=4_000_000);
            if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS"))) builder.WebHost.UseUrls("http://127.0.0.1:5065");
            var app=builder.Build();app.UsePathBase(Environment.GetEnvironmentVariable("PORTFOLIO_PATH_BASE")??"/apps/loan-portfolio-etl");
            app.Use(async(ctx,next)=>{try {await next();}catch(ArgumentException ex){ctx.Response.StatusCode=400;await ctx.Response.WriteAsJsonAsync(new{error=ex.Message});}catch(BadHttpRequestException ex){ctx.Response.StatusCode=ex.StatusCode;await ctx.Response.WriteAsJsonAsync(new{error="Invalid request body."});}catch(Exception ex){Console.Error.WriteLine(ex);ctx.Response.StatusCode=500;await ctx.Response.WriteAsJsonAsync(new{error="ETL failed. Check the data schema and server log."});}});
            app.UseDefaultFiles();app.UseStaticFiles();app.UseRouting();
            MapEndpoints(app);
            await app.RunAsync();return 0;
        } catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
    }
    public static void MapEndpoints(WebApplication app,string prefix="",string? staticRoot=null,string? evidenceRoot=null)
    {
        var routes=app.MapGroup(prefix);
        if(staticRoot is not null) {
            routes.MapGet("/",()=>Results.File(Path.Combine(staticRoot,"index.html"),"text/html"));
            routes.MapGet("/app.js",()=>Results.File(Path.Combine(staticRoot,"app.js"),"text/javascript"));
            routes.MapGet("/style.css",()=>Results.File(Path.Combine(staticRoot,"style.css"),"text/css"));
        }
            var gate=new SemaphoreSlim(1,1);
            async Task<IResult> Run(RunRequest request,string? region,HttpContext ctx)
            {
                if(!await gate.WaitAsync(0,ctx.RequestAborted)) return Results.Json(new{error="ETL is busy. Please retry."},statusCode:429);
                string root=Path.Combine(Path.GetTempPath(),"portfolio-etl-runs");Directory.CreateDirectory(root);
                string folder=Path.Combine(root,Guid.NewGuid().ToString("N"));
                try {
                    return await Task.Run<IResult>(()=>{
                        object result;using(var p=new Pipeline(folder)) {result=p.Run(request);if(region is not null)return Results.Json(p.Olap(region));}
                        // Close DuckDB before packaging its file. Results travel with this request: no sticky session needed.
                        using var memory=new MemoryStream();using(var zip=new ZipArchive(memory,ZipArchiveMode.Create,true)) foreach(var file in Directory.EnumerateFiles(folder)) {if(Path.GetFileName(file).EndsWith(".wal"))continue;zip.CreateEntryFromFile(file,Path.GetFileName(file),CompressionLevel.SmallestSize);}
                        return Results.Json(new{result,archiveBase64=Convert.ToBase64String(memory.ToArray()),parquetBase64=Convert.ToBase64String(File.ReadAllBytes(Path.Combine(folder,"loan_portfolio_summary.parquet")))});
                    },ctx.RequestAborted);
                } finally { if(Path.GetDirectoryName(Path.GetFullPath(folder))==Path.GetFullPath(root)&&Directory.Exists(folder))Directory.Delete(folder,true);gate.Release(); }
            }
            routes.MapGet("/api/health",()=>new{status="ok",application="Portfolio Flow",runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription});
            routes.MapGet("/api/demo",()=>new{asOf="2026-10-31",files=Demo.Generate(),provenance="Synthetic training data; seed 9; no personal borrower data."});
            routes.MapGet("/api/verification",()=>Results.File(Path.Combine(evidenceRoot??Path.Combine(AppContext.BaseDirectory,"evidence"),"verification.json"),"application/json"));
            routes.MapPost("/api/run",(RunRequest r,HttpContext ctx)=>Run(r,null,ctx));
            routes.MapPost("/api/olap",(OlapRequest r,HttpContext ctx)=>Run(new(r.AsOf,r.Files),r.Region,ctx));
    }

}
public record OlapRequest(string AsOf,Dictionary<string,string> Files,string Region="all");
