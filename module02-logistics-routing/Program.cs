using System.Text.Json;
namespace LogisticsRouting;

public static class Program
{
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    static string? Value(string[] args,string key){var i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var root=AppContext.BaseDirectory;var data=Path.Combine(root,"data","scenario.sql");var command=args.FirstOrDefault()??"serve";
            if(command=="prepare"){Database.Prepare(data,Value(args,"--db")??"results/logistics.duckdb");Console.WriteLine("DuckDB database created; existing files are never overwritten.");return 0;}
            if(command!="serve")
            {
                object result=command switch{"verify"=>Verification.Run(data),"experiment"=>Search.Experiment(Database.Load(data,ReadOptions(args),Value(args,"--db")),ReadOptions(args)),_=>throw new ArgumentException("Commands: serve, prepare --db path, experiment [--db path] [--options path], verify [--output path].")};
                var json=JsonSerializer.Serialize(result,Json);if(Value(args,"--output") is {} output){Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);await File.WriteAllTextAsync(output,json);}Console.WriteLine(json);return 0;
            }
            var builder=WebApplication.CreateBuilder();if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5092");var app=builder.Build();
            MapEndpoints(app,"/apps/logistics-routing",Path.Combine(root,"wwwroot"),Path.Combine(root,"data"),Path.Combine(root,"evidence"));app.MapGet("/",()=>Results.Redirect("/apps/logistics-routing/"));await app.RunAsync();return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    static Options ReadOptions(string[] args)=>Value(args,"--options") is {} p?JsonSerializer.Deserialize<Options>(File.ReadAllText(p),Json)??throw new ArgumentException("Missing options."):new();
    public static void MapEndpoints(WebApplication app,string prefix,string web,string data,string evidence)
    {
        foreach(var file in new[]{"index.html","app.js","style.css","theory.json"}){var path=Path.Combine(web,file);var type=file.EndsWith(".css")?"text/css":file.EndsWith(".js")?"application/javascript":file.EndsWith(".json")?"application/json":"text/html";app.MapGet(prefix+"/"+(file=="index.html"?"":file),()=>Results.File(path,type));}
        var sql=Path.Combine(data,"scenario.sql");var gate=new SemaphoreSlim(1,1);
        app.MapGet(prefix+"/api/health",()=>new{status="ok",variant=9,database="DuckDB",mode="actual-csharp-aco-de-mamdani"});
        app.MapGet(prefix+"/api/config",()=>new{defaults=new Options(),scenario=Database.Load(sql,new()),rules=Fuzzy.Rules,queries=Database.Queries,author="Микола Космачевський",objective="2*km + 0.12*duration + priorityWeight*SUM(priority*serviceStart) + 40 per used vehicle",theoryQuestions=new[]{9,24,39,54},origin="Synthetic coordinates, straight-line distances, no live road or client data."});
        app.MapGet(prefix+"/api/verification",()=>Results.File(Path.Combine(evidence,"verification.json"),"application/json"));
        app.MapGet(prefix+"/api/sql",()=>Results.File(sql,"text/plain","logistics-scenario.sql"));
        app.MapGet(prefix+"/api/database",()=>DatabaseFile(sql));
        async Task<IResult> Run(Options options,HttpContext context)
        {
            try
            {
                options.Validate();if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="An experiment is running. Please retry after it finishes."},statusCode:429);
                try{return Results.Json(await Task.Run(()=>Search.Experiment(Database.Load(sql,options),options,context.RequestAborted),context.RequestAborted),Json);}finally{gate.Release();}
            }
            catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}
        }
        app.MapPost(prefix+"/api/run",(Func<Options,HttpContext,Task<IResult>>)Run);
    }
    static IResult DatabaseFile(string sql)
    {
        var path=Path.Combine(Path.GetTempPath(),"logistics-"+Guid.NewGuid().ToString("N")+".duckdb");
        try{Database.Prepare(sql,path);return Results.File(File.ReadAllBytes(path),"application/octet-stream","logistics.duckdb");}
        finally{if(File.Exists(path))File.Delete(path);if(File.Exists(path+".wal"))File.Delete(path+".wal");}
    }
}

