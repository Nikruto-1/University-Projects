using System.Text.Json;
namespace RetailBehavior;
public static class Program
{
 public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
 static string? Value(string[] args,string key){var i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
 public static async Task<int> Main(string[] args)
 {
  try
  {
   var root=AppContext.BaseDirectory;var folder=Path.Combine(root,"data");var command=args.FirstOrDefault()??"serve";
   if(command!="serve")
   {
    object result=command switch{"verify"=>Verification.Run(folder),"examples"=>await Examples.RunAsync(),"train"=>new Experiment(Dataset.Load(Path.Combine(folder,"events.csv.gz")),new()).Result,_=>throw new ArgumentException("Commands: serve, train, examples, verify. Optional --output file.")};
    var json=JsonSerializer.Serialize(result,Json);if(Value(args,"--output") is {} path){Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);await File.WriteAllTextAsync(path,json);}Console.WriteLine(json);return 0;
   }
   var builder=WebApplication.CreateBuilder();if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5096");var app=builder.Build();MapEndpoints(app,"/apps/retail-behavior",Path.Combine(root,"wwwroot"),folder,Path.Combine(root,"evidence"));app.MapGet("/",()=>Results.Redirect("/apps/retail-behavior/"));await app.RunAsync();return 0;
  }
  catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
 public static void MapEndpoints(WebApplication app,string prefix,string web,string data,string evidence)
 {
  foreach(var name in new[]{"index.html","style.css","app.js","theory.json"}){var file=Path.Combine(web,name);var type=name.EndsWith(".js")?"application/javascript":name.EndsWith(".css")?"text/css":name.EndsWith(".json")?"application/json":"text/html";app.MapGet(prefix+"/"+(name=="index.html"?"":name),()=>Results.File(file,type));}
  var dataset=new Lazy<Dataset>(()=>Dataset.Load(Path.Combine(data,"events.csv.gz")));var gate=new SemaphoreSlim(1,1);var models=new System.Collections.Concurrent.ConcurrentDictionary<string,Experiment>();
  async Task<Experiment> GetModel(Options options,bool force,CancellationToken token)
  {
   options.Validate();var key=JsonSerializer.Serialize(options,Json);if(!force&&models.TryGetValue(key,out var existing))return existing;
   if(!await gate.WaitAsync(0,token))throw new BusyException();
   try{if(!force&&models.TryGetValue(key,out existing))return existing;var model=await Task.Run(()=>new Experiment(dataset.Value,options,token),token);if(models.Count>=3)models.Clear();models[key]=model;return model;}finally{gate.Release();}
  }
  app.MapGet(prefix+"/api/health",()=>new{status="ok",mode="csharp-implicit-als-retailrocket"});
  app.MapGet(prefix+"/api/config",()=>new{defaults=new Options(),dataset=dataset.Value.Info,provenance=JsonDocument.Parse(File.ReadAllText(Path.Combine(data,"provenance.json"))).RootElement.Clone(),users=dataset.Value.Users.Select(id=>new{id,trainingEvents=dataset.Value.Events.Count(e=>e.User==id&&e.Timestamp<Dataset.ValidationEnd)}),items=dataset.Value.Items,author="Микола Космачевський"});
  app.MapGet(prefix+"/api/analytics",()=>Behavior.Analyze(dataset.Value));
  app.MapGet(prefix+"/api/verification",()=>Results.File(Path.Combine(evidence,"verification.json"),"application/json"));
  app.MapGet(prefix+"/api/examples",()=>Results.File(Path.Combine(evidence,"examples.json"),"application/json"));
  app.MapGet(prefix+"/api/source-audit",()=>Results.File(Path.Combine(evidence,"source-audit.json"),"application/json"));
  app.MapGet(prefix+"/api/dataset",()=>Results.File(Path.Combine(data,"events.csv.gz"),"application/gzip","retailrocket-events.csv.gz"));
  async Task<IResult> Train(Options options,HttpContext context)
  {
   try{return Results.Json((await GetModel(options,true,context.RequestAborted)).Result,Json);}
   catch(ArgumentException e){return Results.BadRequest(new{error=e.Message});}catch(BusyException){return Results.Json(new{error="Training is already running. Retry after it finishes."},statusCode:429);}
  }
  app.MapPost(prefix+"/api/train",(Func<Options,HttpContext,Task<IResult>>)Train);
  async Task<IResult> Recommend(RecommendRequest request,HttpContext context)
  {
   try{var current=await GetModel(request.Options??new(),false,context.RequestAborted);return Results.Json(current.Recommend(request.UserId,request.Method,request.TopK,request.Session),Json);}catch(ArgumentException e){return Results.BadRequest(new{error=e.Message});}catch(BusyException){return Results.Json(new{error="Training is already running. Retry after it finishes."},statusCode:429);}
  }
  app.MapPost(prefix+"/api/recommend",(Func<RecommendRequest,HttpContext,Task<IResult>>)Recommend);
  app.MapGet(prefix+"/api/history/{user:int}",(int user)=>Results.Json(dataset.Value.Events.Where(e=>e.User==user&&e.Timestamp<Dataset.ValidationEnd).Select(e=>new{e.Timestamp,itemId=e.Item,action=e.Action}).TakeLast(100),Json));
 }
}
public sealed record RecommendRequest(int UserId=0,string Method="Implicit ALS",int TopK=5,SessionEvent[]? Session=null,Options? Options=null);
public sealed class BusyException:Exception;
