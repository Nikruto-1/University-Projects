using System.IO.Compression;
using System.Text.Json;
namespace RetailCategoryAnalytics;

public static class Program
{
    static string? Value(string[] args,string key){int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
    static void Write(string? path,object result){string text=Codec.Encode(result);if(path is not null){string full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,text+"\n");}Console.WriteLine(text);}
    public static async Task<int> Main(string[] args)
    {
        try
        {
            string command=args.FirstOrDefault()??"serve";
            if(command=="verify"){Write(Value(args,"--output"),Verification.Run());return 0;}
            if(command=="generate")
            {
                string path=Path.GetFullPath(Value(args,"--output")??"data");Directory.CreateDirectory(path);
                var demo=JsonSerializer.SerializeToElement(InputData.Demo(),Codec.Json);
                foreach(var (field,file) in new[]{("salesCsv","sales.csv"),("productsJson","products.json"),("refreshCsv","refresh.csv")})File.WriteAllText(Path.Combine(path,file),demo.GetProperty(field).GetString());
                Write(null,new{folder=path,source="Synthetic retail data, seed 9"});return 0;
            }
            if(command=="analyze")
            {
                string path=Path.GetFullPath(Value(args,"--output")??"results/retail");
                if(Directory.Exists(path)&&Directory.EnumerateFileSystemEntries(path).Any())throw new ArgumentException("Choose a new or empty output folder.");
                var input=new RunRequest(File.ReadAllText(Value(args,"--sales")??"data/sales.csv"),File.ReadAllText(Value(args,"--products")??"data/products.json"),
                  new(Value(args,"--from"),Value(args,"--to"),Value(args,"--store")),Value(args,"--refresh") is {} refresh?File.ReadAllText(refresh):null);
                using(var engine=new RetailEngine(path))Write(Path.Combine(path,"result.json"),engine.Run(input));return 0;
            }
            if(command!="serve")throw new ArgumentException("Commands: serve, generate, analyze, verify.");
            var builder=WebApplication.CreateBuilder();builder.WebHost.ConfigureKestrel(x=>x.Limits.MaxRequestBodySize=7_000_000);
            if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5068");
            var app=builder.Build();app.UsePathBase(Environment.GetEnvironmentVariable("RETAIL_PATH_BASE")??"/apps/retail-category-analytics");
            app.Use(async(ctx,next)=>{try{await next();}catch(ArgumentException ex){ctx.Response.StatusCode=400;await ctx.Response.WriteAsJsonAsync(new{error=ex.Message});}catch(BadHttpRequestException ex){ctx.Response.StatusCode=ex.StatusCode;await ctx.Response.WriteAsJsonAsync(new{error="Invalid request body."});}catch(Exception ex){Console.Error.WriteLine(ex);ctx.Response.StatusCode=500;await ctx.Response.WriteAsJsonAsync(new{error="Retail analysis failed. See the server log."});}});
            app.UseDefaultFiles();app.UseStaticFiles();app.UseRouting();MapEndpoints(app);await app.RunAsync();return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    public static void MapEndpoints(WebApplication app,string prefix="",string? staticRoot=null,string? evidenceRoot=null)
    {
        var routes=app.MapGroup(prefix);var gate=new SemaphoreSlim(1,1);
        if(staticRoot is not null)foreach(var (file,mime) in new[]{("index.html","text/html"),("app.js","text/javascript"),("style.css","text/css")})
        {string local=file;string contentType=mime;routes.MapGet(file=="index.html"?"/":"/"+file,()=>Results.File(Path.Combine(staticRoot,local),contentType));}
        routes.MapGet("/api/health",()=>new{status="ok",application="Retail Lens",runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription});
        routes.MapGet("/api/demo",(int? days,int? receiptsPerDay,int? seed)=>InputData.Demo(days??30,receiptsPerDay??30,seed??9));
        routes.MapGet("/api/verification",()=>Results.File(Path.Combine(evidenceRoot??Path.Combine(AppContext.BaseDirectory,"evidence"),"verification.json"),"application/json"));
        routes.MapPost("/api/analyze",async(RunRequest input,HttpContext context)=>
        {
            if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="An analysis is already running; try again shortly."},statusCode:429);
            string parent=Path.Combine(Path.GetTempPath(),"retail-lens-runs");string folder=Path.Combine(parent,Guid.NewGuid().ToString("N"));
            try
            {
                return await Task.Run<IResult>(()=>
                {
                    RunResult result;using(var engine=new RetailEngine(folder))result=engine.Run(input);
                    File.WriteAllText(Path.Combine(folder,"result.json"),Codec.Encode(result));
                    using var buffer=new MemoryStream();using(var archive=new ZipArchive(buffer,ZipArchiveMode.Create,true))foreach(var file in Directory.EnumerateFiles(folder,"*",SearchOption.AllDirectories))
                    {
                        if(file.EndsWith(".duckdb",StringComparison.Ordinal)||file.EndsWith(".wal",StringComparison.Ordinal))continue;
                        archive.CreateEntryFromFile(file,Path.GetRelativePath(folder,file).Replace('\\','/'),CompressionLevel.SmallestSize);
                    }
                    return Results.Json(new{result,archiveBase64=Convert.ToBase64String(buffer.ToArray())},Codec.Json);
                },context.RequestAborted);
            }
            finally
            {
                if(Path.GetDirectoryName(Path.GetFullPath(folder))==Path.GetFullPath(parent)&&Directory.Exists(folder))Directory.Delete(folder,true);gate.Release();
            }
        });
    }
}
