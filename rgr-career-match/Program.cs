using CareerMatch;
using System.Text.Json;
using System.Text.Encodings.Web;

var root=Directory.GetCurrentDirectory();
if(!Directory.Exists(Path.Combine(root,"data")))root=AppContext.BaseDirectory;
var engine=new Engine(root);
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web){WriteIndented=true,Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
if(args.Contains("benchmark")){
    Directory.CreateDirectory(Path.Combine(root,"results"));
    File.WriteAllText(Path.Combine(root,"results","benchmark.json"),JsonSerializer.Serialize(engine.Benchmark(),json));
    Console.WriteLine("Saved results/benchmark.json");return;
}
var builder=WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o=>o.SerializerOptions.Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
builder.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=ResumeReader.MaxBytes+65536);
var app=builder.Build();
var pathBase=Environment.GetEnvironmentVariable("CAREER_PATH_BASE");
if(!string.IsNullOrEmpty(pathBase))app.UsePathBase(pathBase);
app.Use(async(ctx,next)=>{ctx.Response.Headers["X-Content-Type-Options"]="nosniff";ctx.Response.Headers["Referrer-Policy"]="no-referrer";await next();});
app.UseDefaultFiles();app.UseStaticFiles();
app.MapGet("/api/health",()=>new{status="ok",jobs=engine.Jobs.Length,dimensions=engine.Basis.Length});
app.MapGet("/api/catalog",()=>new{jobs=engine.Jobs,resumes=engine.Resumes,skills=engine.Skills,methods=Engine.Methods,notice=Engine.Notice});
app.MapPost("/api/skills",(TextInput input)=>string.IsNullOrWhiteSpace(input.Text)||input.Text.Length>16000?Results.BadRequest(new{error="Введіть текст до 16000 символів."}):Results.Ok(engine.ExtractSkills(input.Text)));
app.MapPost("/api/resume/extract",async(HttpRequest request)=>{
    if(!request.HasFormContentType)return Results.BadRequest(new{error="Потрібний файл PDF, DOCX або TXT."});
    try{
        var form=await request.ReadFormAsync();var file=form.Files.GetFile("file");
        if(file==null||file.Length==0||file.Length>ResumeReader.MaxBytes)return Results.BadRequest(new{error="Завантажте один файл до 5 МБ."});
        using var buffer=new MemoryStream();await file.CopyToAsync(buffer);
        return Results.Ok(ResumeReader.Read(buffer.ToArray(),file.FileName));
    }catch(Exception e) when(e is not OutOfMemoryException){
        return Results.BadRequest(new{error=e is ArgumentException?e.Message:"Не вдалося прочитати файл. Перевірте формат, цілісність і відсутність пароля. Для сканів потрібний текстовий шар або OCR."});
    }
});
app.MapPost("/api/rank",(RankRequest req)=>{try{return Results.Ok(engine.Rank(req));}catch(ArgumentException e){return Results.BadRequest(new{error=e.Message});}});
app.MapGet("/api/evaluation",()=>{var file=Path.Combine(root,"results","benchmark.json");return File.Exists(file)?Results.Text(File.ReadAllText(file),"application/json"):Results.NotFound(new{error="Виконайте dotnet run -- benchmark"});});
app.MapGet("/api/data/{name}",(string name)=>new[]{"jobs","resumes","qrels","provenance"}.Contains(name)?Results.File(Path.Combine(engine.DataPath,name+".json"),"application/json",name+".json"):Results.NotFound());
app.Run();
record TextInput(string Text);
