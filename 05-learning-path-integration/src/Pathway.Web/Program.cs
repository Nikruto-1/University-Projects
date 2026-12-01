using System.Text.Json;
using Pathway;
namespace Pathway.Web;
public static class Program
{
 public static async Task<int> Main(string[] args)
 {
  try
  {
   var root=AppContext.BaseDirectory;var data=Path.Combine(root,"data/project-data.json");var command=args.FirstOrDefault()??"serve";
   if(command!="serve")
   {
    object result=command switch{"verify"=>Verification.Run(data),"train"=>new Experiment(Dataset.Load(data)).Result,"export-csv"=>new{csv=Dataset.Load(data).Csv},_=>throw new ArgumentException("Commands: serve,train,verify,export-csv; optional --output file.")};
    var json=JsonSerializer.Serialize(result,Dataset.Json);var i=Array.IndexOf(args,"--output");if(i>=0&&i+1<args.Length){var p=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(Path.GetDirectoryName(p)!);await File.WriteAllTextAsync(p,json);}Console.WriteLine(json);return 0;
   }
   var builder=WebApplication.CreateBuilder();if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5099");var app=builder.Build();MapEndpoints(app,"/apps/learning-paths",Path.Combine(root,"wwwroot"),Path.Combine(root,"data"),Path.Combine(root,"evidence"),Path.Combine(root,"notebooks"));app.MapGet("/",()=>Results.Redirect("/apps/learning-paths/"));await app.RunAsync();return 0;
  }
  catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
 public static void MapEndpoints(WebApplication app,string prefix,string web,string data,string evidence,string notebooks)
 {
  foreach(var name in new[]{"index.html","style.css","app.js","theory.json","translations.json"}){var file=Path.Combine(web,name);var type=name.EndsWith(".js")?"application/javascript":name.EndsWith(".css")?"text/css":name.EndsWith(".json")?"application/json":"text/html";app.MapGet(prefix+"/"+(name=="index.html"?"":name),()=>Results.File(file,type));}
  var source=new Lazy<Dataset>(()=>Dataset.Load(Path.Combine(data,"project-data.json")));var cache=new System.Collections.Concurrent.ConcurrentDictionary<string,Experiment>();var gate=new SemaphoreSlim(1,1);
  Experiment Get(TrainRequest request)
  {
   var dataset=request.Csv is null?source.Value:new Dataset(source.Value.Data,request.Csv);var options=request.Options??new();options.Validate();var key=dataset.Fingerprint+":"+options.Seed;
   if(cache.TryGetValue(key,out var found))return found;
   gate.Wait();try{if(cache.TryGetValue(key,out found))return found;var model=new Experiment(dataset,options);if(cache.Count>=4)cache.Clear();cache[key]=model;return model;}finally{gate.Release();}
  }
  app.MapGet(prefix+"/api/health",()=>new{status="ok",mode="csharp-ridge-project-integration"});
  app.MapGet(prefix+"/api/config",()=>new{defaults=new Options(),dataset=source.Value.Data,csv=source.Value.Csv,fingerprint=source.Value.Fingerprint,methods=Experiment.Methods,author="Микола Космачевський",provenance=JsonDocument.Parse(File.ReadAllText(Path.Combine(data,"provenance.json"))).RootElement.Clone()});
  app.MapGet(prefix+"/api/verification",()=>Results.File(Path.Combine(evidence,"verification.json"),"application/json"));
  app.MapGet(prefix+"/api/notebook-verification",()=>Results.File(Path.Combine(evidence,"notebook-verification.json"),"application/json"));
  app.MapGet(prefix+"/api/notebook",()=>Results.File(Path.Combine(notebooks,"learning-paths.ipynb"),"application/x-ipynb+json","learning-paths.ipynb"));
  app.MapPost(prefix+"/api/train",(TrainRequest request)=>{try{return Results.Json(Get(request).Result,Dataset.Json);}catch(ArgumentException e){return Results.BadRequest(new{error=e.Message});}});
  app.MapPost(prefix+"/api/recommend",(RecommendRequest request)=>{try{return Results.Json(Get(new(request.Csv,request.Options)).Recommend(request.ProfileId,request.Method,request.TopK,request.Preferences,request.ExcludedIds),Dataset.Json);}catch(ArgumentException e){return Results.BadRequest(new{error=e.Message});}});
 }
}
public sealed record TrainRequest(string? Csv=null,Options? Options=null);
public sealed record RecommendRequest(string ProfileId="beginner",string Method="Ridge regression",int TopK=3,double[]? Preferences=null,string[]? ExcludedIds=null,string? Csv=null,Options? Options=null);
