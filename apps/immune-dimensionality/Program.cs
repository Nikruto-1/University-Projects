using System.Text.Json;
namespace ImmuneProjection;
public sealed record ExampleRequest(int Seed=9,bool SourceScaler=false);
public static class Program
{
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    static string? Value(string[] args,string key){int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
    static void Write(string? file,object value){string json=JsonSerializer.Serialize(value,Json);if(file is null){Console.WriteLine(json);return;}Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);File.WriteAllText(file,json+"\n");Console.WriteLine(Path.GetFullPath(file));}
    public static async Task<int> Main(string[] args)
    {
        try
        {
            string command=args.FirstOrDefault()??"serve",root=Value(args,"--data")??Path.Combine(AppContext.BaseDirectory,"data");
            if(command=="verify"){Write(Value(args,"--output"),Verification.Run(root));return 0;}
            var options=Value(args,"--options") is {} file?JsonSerializer.Deserialize<Options>(File.ReadAllText(file),Json)??new():new Options();options.Validate();
            if(command=="example"){Write(Value(args,"--output"),HandoutExample.Run(root,options.Seed,args.Contains("--source-scaler")));return 0;}
            if(command=="experiment"){var data=Data.Wine(root);Write(Value(args,"--output"),new{projection=Experiments.Compare(data,options),study=Experiments.Study(data,options),example=HandoutExample.Run(root),sourceExample=HandoutExample.Run(root,sourceScaler:true)});return 0;}
            if(command!="serve")throw new ArgumentException("Commands: serve, verify, example [--source-scaler], experiment [--options file] [--output file] [--data folder].");
            var builder=WebApplication.CreateBuilder();builder.WebHost.ConfigureKestrel(k=>k.Limits.MaxRequestBodySize=16384);
            if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5084");
            var app=builder.Build();app.UsePathBase("/apps/immune-dimensionality");MapEndpoints(app,"",Path.Combine(builder.Environment.ContentRootPath,"wwwroot"),Path.Combine(builder.Environment.ContentRootPath,"data"),Path.Combine(builder.Environment.ContentRootPath,"evidence"));await app.RunAsync();return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
    public static void MapEndpoints(WebApplication app,string prefix,string staticRoot,string dataRoot,string evidenceRoot)
    {
        var routes=app.MapGroup(prefix);var gate=new SemaphoreSlim(1,1);var dataset=new Lazy<Dataset>(()=>Data.Wine(dataRoot));
        foreach(var(name,mime) in new[]{("index.html","text/html"),("app.js","text/javascript"),("style.css","text/css"),("theory.json","application/json")})
        {string file=name,type=mime;routes.MapGet(name=="index.html"?"/":"/"+name,()=>Results.File(Path.Combine(staticRoot,file),type));}
        routes.MapGet("/api/health",()=>new{status="ok",application="Immune Lens",inputDimensions=13,outputDimensions=2});
        routes.MapGet("/api/config",()=>Results.Json(new{defaults=new Options(),records=dataset.Value.X.Length,inputDimensions=13,outputDimensions=2,trainRecords=124,testRecords=54,features=dataset.Value.Features,sha256=Data.WineSha},Json));
        routes.MapGet("/api/verification",()=>Results.File(Path.Combine(evidenceRoot,"verification.json"),"application/json"));
        routes.MapGet("/api/provenance",()=>Results.File(Path.Combine(dataRoot,"provenance.json"),"application/json"));
        routes.MapGet("/api/wine",()=>Results.File(Path.Combine(dataRoot,"wine.data"),"text/csv","wine.data"));
        async Task<IResult> Execute(Func<CancellationToken,object> operation,HttpContext context)
        {
            if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="An immune experiment is running on this instance. Try again shortly."},statusCode:429);
            try{return await Task.Run<IResult>(()=>Results.Json(operation(context.RequestAborted),Json),context.RequestAborted);}
            catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}
            finally{gate.Release();}
        }
        routes.MapPost("/api/compare",(Options options,HttpContext context)=>Execute(token=>Experiments.Compare(dataset.Value,options,token),context));
        routes.MapPost("/api/study",(Options options,HttpContext context)=>Execute(token=>Experiments.Study(dataset.Value,options,token),context));
        routes.MapPost("/api/example",(ExampleRequest input,HttpContext context)=>Execute(token=>{if(input.Seed<1||input.Seed>1000000)throw new ArgumentException("Invalid example seed.");return HandoutExample.Run(dataRoot,input.Seed,input.SourceScaler,token);},context));
    }
}
