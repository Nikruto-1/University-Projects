using VideoRanking;
using System.Text.Json;
namespace VideoRanking.Web;
public static class Program
{
 public static async Task<int> Main(string[] args)
 {
  try{
   if(args.FirstOrDefault()=="verify"){var proof=Verification.Run(Path.Combine(AppContext.BaseDirectory,"data"));var json=JsonSerializer.Serialize(proof,Dataset.Json);var i=Array.IndexOf(args,"--output");if(i>=0){var file=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(Path.GetDirectoryName(file)!);File.WriteAllText(file,json);}Console.WriteLine(json);return 0;}
   var builder=WebApplication.CreateBuilder();if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5100");var app=builder.Build();var root=AppContext.BaseDirectory;MapEndpoints(app,"/apps/video-content-ranking",Path.Combine(root,"wwwroot"),Path.Combine(root,"data"),Path.Combine(root,"evidence"));app.MapGet("/",()=>Results.Redirect("/apps/video-content-ranking/"));await app.RunAsync();return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
 public static void MapEndpoints(WebApplication app,string prefix,string web,string data,string evidence)
 {
  foreach(var name in new[]{"index.html","style.css","app.js","theory.json"}){var file=Path.Combine(web,name);var mime=name.EndsWith(".js")?"application/javascript":name.EndsWith(".css")?"text/css":name.EndsWith(".json")?"application/json":"text/html";app.MapGet(prefix+"/"+(name=="index.html"?"":name),()=>Results.File(file,mime));}
  var source=new Lazy<Dataset>(()=>new(data));var ranker=new Lazy<Ranker>(()=>new(source.Value));var gate=new SemaphoreSlim(1,1);
  app.MapGet(prefix+"/api/health",()=>new{status="ok",mode="csharp-bm25-fasttext-colbert-local-vectors"});
  app.MapGet(prefix+"/api/config",()=>new{dataset=source.Value.Corpus,defaults=new RunRequest(),source.Value.Fingerprint,fastText=source.Value.FastText.Provenance,colbert=source.Value.Colbert.Provenance,benchmarkScope=Ranker.Scope,methods=Ranker.Methods,author="Микола Космачевський"});
  app.MapGet(prefix+"/api/verification",()=>Results.File(Path.Combine(evidence,"verification.json"),"application/json"));
  app.MapGet(prefix+"/api/query-embedding/{id}",(string id)=>{var q=source.Value.Corpus.Queries.SingleOrDefault(x=>x.Id==id);if(q==null)return Results.NotFound();var row=source.Value.Colbert.Rows.Single(x=>x.Role=="query"&&x.Id==id);var p=source.Value.Colbert.Provenance;var words=Dataset.Tokenize(q.Text).Distinct().Where(source.Value.FastText.Vectors.ContainsKey).ToDictionary(w=>w,w=>source.Value.FastText.Vectors[w]);return Results.Json(new QueryEmbedding(q.Text,p.GetProperty("model").GetString()!,p.GetProperty("revision").GetString()!,p.GetProperty("tokenizerSha256").GetString()!,row.Tokens,row.Vectors,words),Dataset.Json);});
  app.MapPost(prefix+"/api/compare",async(RunRequest request,HttpContext context)=>{
   if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="A comparison is running. Please retry."},statusCode:429);
   try{return Results.Json(ranker.Value.Run(request),Dataset.Json);}catch(ArgumentException e){return Results.BadRequest(new{error=e.Message});}finally{gate.Release();}
  });
 }
}
