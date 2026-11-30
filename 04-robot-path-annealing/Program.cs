using System.Text.Json;
namespace RobotPathAnnealing;
public static class Program
{
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    static string? Value(string[] a,string key){int i=Array.IndexOf(a,key);return i>=0&&i+1<a.Length?a[i+1]:null;}
    static void Write(string? path,object value)
    {
        string json=JsonSerializer.Serialize(value,Json);if(path is null){Console.WriteLine(json);return;}
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);File.WriteAllText(path,json+"\n");Console.WriteLine(Path.GetFullPath(path));
    }
    public static async Task<int> Main(string[] args)
    {
        try
        {
            string command=args.FirstOrDefault()??"serve";
            if(command=="verify"){Write(Value(args,"--output"),Verification.Run());return 0;}
            var options=Value(args,"--options") is {} file?JsonSerializer.Deserialize<Options>(File.ReadAllText(file),Json)??new():new Options();options.Validate();
            if(command=="experiment"){Write(Value(args,"--output"),new{comparison=Search.Compare(options),study=Search.Study(options),example=HandoutExample.Run(options.Seed)});return 0;}
            if(command=="example"){Write(Value(args,"--output"),HandoutExample.Run(options.Seed));return 0;}
            if(command!="serve")throw new ArgumentException("Commands: serve, verify, example, experiment [--options file.json] [--output result.json].");
            var builder=WebApplication.CreateBuilder();builder.WebHost.ConfigureKestrel(k=>k.Limits.MaxRequestBodySize=32768);
            if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5080");
            var app=builder.Build();app.UsePathBase("/apps/robot-path-annealing");MapEndpoints(app,"",Path.Combine(builder.Environment.ContentRootPath,"wwwroot"),Path.Combine(builder.Environment.ContentRootPath,"evidence"));await app.RunAsync();return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    public static void MapEndpoints(WebApplication app,string prefix,string staticRoot,string evidenceRoot)
    {
        var routes=app.MapGroup(prefix);var gate=new SemaphoreSlim(1,1);
        foreach(var (name,mime) in new[]{("index.html","text/html"),("app.js","text/javascript"),("style.css","text/css"),("theory.json","application/json")})
        {string file=name,type=mime;routes.MapGet(name=="index.html"?"/":"/"+name,()=>Results.File(Path.Combine(staticRoot,file),type));}
        routes.MapGet("/api/health",()=>new{status="ok",application="Anneal Route",dimensions=3,algorithms=new[]{"SA","GA"}});
        routes.MapGet("/api/config",()=>Results.Json(new{defaults=new Options(),world=World.Description()},Json));
        routes.MapGet("/api/verification",()=>Results.File(Path.Combine(evidenceRoot,"verification.json"),"application/json"));
        var example=new Lazy<object>(()=>HandoutExample.Run());routes.MapGet("/api/example",()=>Results.Json(example.Value,Json));
        async Task<IResult> Execute(Options options,bool study,HttpContext context)
        {
            try{options.Validate();}catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}
            if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="Another robot experiment is running. Please try again shortly."},statusCode:429);
            try{return await Task.Run<IResult>(()=>Results.Json(study?(object)Search.Study(options,context.RequestAborted):Search.Compare(options,context.RequestAborted),Json),context.RequestAborted);}
            catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}
            finally{gate.Release();}
        }
        routes.MapPost("/api/compare",(Options options,HttpContext context)=>Execute(options,false,context));
        routes.MapPost("/api/study",(Options options,HttpContext context)=>Execute(options,true,context));
    }
}
