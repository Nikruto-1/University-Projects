using System.IO.Compression;
using System.Text.Json;
namespace StoreRatingAnalytics;
public static class Program
{
 static string? Value(string[] args,string key){int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
 static void Write(string? file,object value){string text=Codec.Encode(value);if(file is not null){Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);File.WriteAllText(file,text+"\n");}Console.WriteLine(text);}
 public static async Task<int> Main(string[] args)
 {
  try
  {
   string command=args.FirstOrDefault()??"serve";
   if(command=="generate")
   {
    var generated=JsonSerializer.SerializeToElement(InputData.Generate(int.Parse(Value(args,"--records")??"20000"),int.Parse(Value(args,"--seed")??"9"),int.Parse(Value(args,"--stores")??"12"),int.Parse(Value(args,"--products")??"40")),Codec.Json);
    string file=Value(args,"--output")??"data/ratings.csv";Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);File.WriteAllText(file,generated.GetProperty("csv").GetString());
    Write(file+".metadata.json",new{source=generated.GetProperty("source").GetString(),records=generated.GetProperty("records").GetInt32(),seed=generated.GetProperty("seed").GetInt32(),sha256=generated.GetProperty("sha256").GetString()});return 0;
   }
   if(command=="verify"){Write(Value(args,"--output"),Verification.Run());return 0;}
   if(command=="analyze")
   {
    string folder=Path.GetFullPath(Value(args,"--output")??"results/ratings");if(Directory.Exists(folder)&&Directory.EnumerateFileSystemEntries(folder).Any())throw new ArgumentException("Choose a new or empty output directory.");
    using var engine=new RatingEngine(folder);var input=new RunRequest(File.ReadAllText(Value(args,"--input")??"data/ratings.csv"),new(int.Parse(Value(args,"--mappers")??"4"),int.Parse(Value(args,"--reducers")??"4"),Value(args,"--store"),Value(args,"--product")));
    var result=engine.Run(input);Write(null,new{folder,result.InputRows,result.SelectedRows,result.Total,result.Checks});return 0;
   }
   if(command!="serve")throw new ArgumentException("Commands: generate, analyze, verify, serve.");
   var builder=WebApplication.CreateBuilder();builder.WebHost.ConfigureKestrel(k=>k.Limits.MaxRequestBodySize=4_000_000);
   if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))builder.WebHost.UseUrls("http://127.0.0.1:5076");
   var app=builder.Build();app.UsePathBase("/apps/store-rating-analytics");MapEndpoints(app,"",Path.Combine(builder.Environment.ContentRootPath,"wwwroot"),Path.Combine(builder.Environment.ContentRootPath,"evidence"));await app.RunAsync();return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
 }
 public static void MapEndpoints(WebApplication app,string prefix,string staticRoot,string evidenceRoot)
 {
  var routes=app.MapGroup(prefix);var gate=new SemaphoreSlim(1,1);
  foreach(var (file,mime) in new[]{("index.html","text/html"),("app.js","text/javascript"),("style.css","text/css"),("theory.json","application/json")})
  {string name=file;string type=mime;routes.MapGet(file=="index.html"?"/":"/"+file,()=>Results.File(Path.Combine(staticRoot,name),type));}
  routes.MapGet("/api/health",()=>new{status="ok",application="Rating Scope",mode="local-parallel-mapreduce-olap",slots=gate.CurrentCount});
  routes.MapGet("/api/verification",()=>Results.File(Path.Combine(evidenceRoot,"verification.json"),"application/json"));
  routes.MapGet("/api/generate",(int? records,int? seed,int? stores,int? products)=>{try{return Results.Json(InputData.Generate(records??20000,seed??9,stores??12,products??40),Codec.Json);}catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}});
  routes.MapPost("/api/catalog",(RunRequest input)=>
  {
   try{var batch=InputData.Read(input.Csv);return Results.Json(new{records=batch.Ratings.Length,batch.DataRows,batch.Rejected,batch.Sha256,stores=batch.Ratings.Select(x=>x.Store).Distinct().Order(StringComparer.Ordinal).ToArray(),products=batch.Ratings.Select(x=>x.Product).Distinct().Order(StringComparer.Ordinal).ToArray()},Codec.Json);}catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}
  });
  routes.MapPost("/api/analyze",async(RunRequest input,HttpContext context)=>
  {
   if(!await gate.WaitAsync(0,context.RequestAborted))return Results.Json(new{error="An analysis is running on this server instance. Try again shortly."},statusCode:429);
   string parent=Path.Combine(Path.GetTempPath(),"rating-scope-runs"),folder=Path.Combine(parent,Guid.NewGuid().ToString("N"));
   try
   {
    return await Task.Run<IResult>(()=>
    {
     RunResult result;using(var engine=new RatingEngine(folder))result=engine.Run(input);
     using var buffer=new MemoryStream();using(var archive=new ZipArchive(buffer,ZipArchiveMode.Create,true))foreach(var file in Directory.EnumerateFiles(folder))archive.CreateEntryFromFile(file,Path.GetFileName(file),CompressionLevel.SmallestSize);
     return Results.Json(new{result,archiveBase64=Convert.ToBase64String(buffer.ToArray())},Codec.Json);
    },context.RequestAborted);
   }
   catch(ArgumentException ex){return Results.Json(new{error=ex.Message},statusCode:400);}
   finally{if(Path.GetDirectoryName(Path.GetFullPath(folder))==Path.GetFullPath(parent)&&Directory.Exists(folder))Directory.Delete(folder,true);gate.Release();}
  });
  routes.MapGet("/api/reference",()=>
  {
   var rows=InputData.Read(InputData.Reference,true).Ratings;var groups=MapReduce.Run(rows,new(2,2),false).Groups;
   return Results.Json(new{csv=InputData.Reference,records=3,scope="Three-row handout example, not the full 10000–50000-record assignment.",stores=groups.OrderBy(x=>x.Key.Store,StringComparer.Ordinal).Select(x=>RatingEngine.Row(x.Key.Store,null,1,x.Value))},Codec.Json);
  });
 }
}
