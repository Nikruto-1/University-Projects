using System.Security.Cryptography;
namespace TradeVisualAnalytics;
public static class Program
{
    static string? Value(string[] args,string key){int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
    static void Write(string? file,object result){string text=Codec.Encode(result);if(file is not null){Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);File.WriteAllText(file,text+"\n");}Console.WriteLine(text);}
    public static async Task<int> Main(string[] args)
    {
        try
        {
            string cmd=args.FirstOrDefault()??"serve";
            string path=Value(args,"--data")??Path.Combine(AppContext.BaseDirectory,"data");
            if(cmd=="fetch")
            {
                var snapshot=await DataAcquisition.Fetch(Value(args,"--cache")??"download-cache");
                Directory.CreateDirectory(path);File.WriteAllText(Path.Combine(path,"snapshot.json"),Codec.Encode(snapshot)+"\n");
                Write(null,new TradeEngine(snapshot).Metadata());return 0;
            }
            var engine=new TradeEngine(Codec.Read<Snapshot>(Path.Combine(path,"snapshot.json")));
            if(cmd=="verify"){Write(Value(args,"--output"),Verification.Run(engine));return 0;}
            if(cmd=="analyze"){Write(Value(args,"--output"),engine.Analyze(new()));return 0;}
            if(cmd!="serve")throw new ArgumentException("Commands: fetch, analyze, verify, serve.");
            var builder=WebApplication.CreateBuilder();
            if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5072");
            var app=builder.Build();app.UsePathBase("/apps/trade-visual-analytics");MapEndpoints(app,"",Path.Combine(builder.Environment.ContentRootPath,"wwwroot"),path);
            await app.RunAsync();return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    public static void MapEndpoints(WebApplication app,string prefix,string staticRoot,string dataRoot)
    {
        string file=Path.Combine(dataRoot,"snapshot.json");var engine=new TradeEngine(Codec.Read<Snapshot>(file));
        string sha=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
        var routes=app.MapGroup(prefix);
        foreach(var (name,mime) in new[]{("index.html","text/html"),("app.js","text/javascript"),("style.css","text/css"),("vendor/d3.min.js","text/javascript"),("vendor/d3-sankey.min.js","text/javascript")})
        {string local=name;string contentType=mime;routes.MapGet(name=="index.html"?"/":"/"+name,()=>Results.File(Path.Combine(staticRoot,local),contentType));}
        routes.MapGet("/api/health",()=>new{status="ok",application="Trade Atlas",snapshotSha256=sha});
        routes.MapGet("/api/metadata",()=>Results.Json(engine.Metadata(),Codec.Json));
        routes.MapGet("/api/verification",()=>Results.Json(Verification.Run(engine),Codec.Json));
        routes.MapGet("/api/snapshot",()=>Results.File(file,"application/json","trade-atlas-snapshot.json"));
        routes.MapPost("/api/analyze",(Query query)=>{try{return Results.Json(engine.Analyze(query),Codec.Json);}catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}});
    }
}
