using System.Text;
using System.Text.Json;
namespace HybridMarketForecast;
public sealed record RunRequest(Options? Options=null,string? Csv=null);
public sealed record ExampleRequest(int Seed=9,bool SourceProtocol=false);
public static class Program
{
 public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
 static string? Value(string[] a,string key){int i=Array.IndexOf(a,key);return i>=0&&i+1<a.Length?a[i+1]:null;}
 static void Write(string? file,object value){string json=JsonSerializer.Serialize(value,Json);if(file is null){Console.WriteLine(json);return;}Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);File.WriteAllText(file,json+"\n");Console.WriteLine(Path.GetFullPath(file));}
 public static async Task<int> Main(string[] args)
 {
  try
  {
   string command=args.FirstOrDefault()??"serve",dataRoot=Value(args,"--data")??Path.Combine(AppContext.BaseDirectory,"data");var o=Value(args,"--options") is{} f?JsonSerializer.Deserialize<Options>(File.ReadAllText(f),Json)??new():new Options();o.Validate();
   if(command=="verify"){Write(Value(args,"--output"),Verification.Run(dataRoot));return 0;}
   if(command=="example"){Write(Value(args,"--output"),HandoutExample.Run(dataRoot,o.Seed,args.Contains("--source-protocol")));return 0;}
   if(command is "experiment" or "generate")
   {
    var bars=Value(args,"--csv") is{} csv?MarketData.Parse(File.ReadAllText(csv)):MarketData.Generate(o.Records,o.Seed);
    if(command=="generate"){string path=Value(args,"--output")??"results/market.csv";Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);File.WriteAllText(path,MarketData.Csv(bars),new UTF8Encoding(false));Console.WriteLine(Path.GetFullPath(path));}
    else Write(Value(args,"--output"),Experiments.Run(bars,o with{Records=bars.Length}));return 0;
   }
   if(command!="serve")throw new ArgumentException("Commands: serve, verify, generate, experiment [--options file] [--csv file], example [--source-protocol].");
   var builder=WebApplication.CreateBuilder();builder.WebHost.ConfigureKestrel(k=>k.Limits.MaxRequestBodySize=16000000);if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5088");var app=builder.Build();app.UsePathBase("/apps/hybrid-market-forecasting");MapEndpoints(app,"",Path.Combine(builder.Environment.ContentRootPath,"wwwroot"),Path.Combine(builder.Environment.ContentRootPath,"data"),Path.Combine(builder.Environment.ContentRootPath,"evidence"));await app.RunAsync();return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
 public static void MapEndpoints(WebApplication app,string prefix,string staticRoot,string dataRoot,string evidenceRoot)
 {
  var routes=app.MapGroup(prefix);var gate=new SemaphoreSlim(1,1);
  foreach(var(name,mime) in new[]{("index.html","text/html"),("app.js","text/javascript"),("style.css","text/css"),("theory.json","application/json")}){string file=name,type=mime;routes.MapGet(name=="index.html"?"/":"/"+name,()=>Results.File(Path.Combine(staticRoot,file),type));}
  routes.MapGet("/api/health",()=>new{status="ok",application="Market Weave",variant=9});routes.MapGet("/api/config",()=>Results.Json(new{defaults=new Options(),features=MarketData.Features,minRecords=10000,maxRecords=50000},Json));routes.MapGet("/api/verification",()=>Results.File(Path.Combine(evidenceRoot,"verification.json"),"application/json"));routes.MapGet("/api/provenance",()=>Results.File(Path.Combine(dataRoot,"provenance.json"),"application/json"));
  async Task<IResult> ExecuteAsync(Func<CancellationToken,Task<IResult>> action,HttpContext context)
  {if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="An experiment is running on this instance. Retry after it completes."},statusCode:429);try{return await action(context.RequestAborted);}catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}catch(System.IO.InvalidDataException){return Results.Json(new{error="Invalid gzip CSV stream."},statusCode:400);}catch(JsonException){return Results.Json(new{error="Invalid experiment options JSON."},statusCode:400);}finally{gate.Release();}}
  Task<IResult> Execute(Func<CancellationToken,IResult> action,HttpContext context)=>ExecuteAsync(token=>Task.Run(()=>action(token),token),context);
  routes.MapPost("/api/generate",(Options options,HttpContext context)=>Execute(_=>{options.Validate();return Results.File(Encoding.UTF8.GetBytes(MarketData.Csv(MarketData.Generate(options.Records,options.Seed))),"text/csv","synthetic-market.csv");},context));
  routes.MapPost("/api/run",(RunRequest input,HttpContext context)=>Execute(token=>{var o=input.Options??new();o.Validate();var bars=input.Csv is null?MarketData.Generate(o.Records,o.Seed):MarketData.Parse(input.Csv);var result=Experiments.Run(bars,o with{Records=bars.Length},token) with{DataKind=input.Csv is null?"synthetic generated CSV":"user-provided CSV; market authenticity not verified"};return Results.Json(result,Json);},context));
  Task<IResult> RunCsv(HttpContext context)=>ExecuteAsync(async token=>{var o=JsonSerializer.Deserialize<Options>(context.Request.Query["options"].ToString(),Json)??new();o.Validate();var csv=await CompressedCsv.ReadAsync(context.Request.Body,token);return await Task.Run<IResult>(()=>{var bars=MarketData.Parse(csv);return Results.Json(Experiments.Run(bars,o with{Records=bars.Length},token) with{DataKind="user-provided CSV via gzip; market authenticity not verified"},Json);},token);},context);
  routes.MapPost("/api/run-csv",(Func<HttpContext,Task<IResult>>)RunCsv);
  routes.MapPost("/api/example",(ExampleRequest input,HttpContext context)=>Execute(token=>Results.Json(HandoutExample.Run(dataRoot,input.Seed,input.SourceProtocol,token),Json),context));
 }
}
