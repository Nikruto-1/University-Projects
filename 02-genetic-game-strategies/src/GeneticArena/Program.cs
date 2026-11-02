using GeneticArena.Examples;
using GeneticArena;

if(args is ["--verify-handout"]) {Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(RastriginExample.Verify()));return;}

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.MaxDepth = 32);
var app = builder.Build();
var pathBase = Environment.GetEnvironmentVariable("GENETIC_PATH_BASE");
if (!string.IsNullOrWhiteSpace(pathBase)) app.UsePathBase(pathBase);
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

app.MapGet("/api/config", () => Results.Ok(GameService.Config()));
app.MapPost("/api/run", (RunRequest request) =>
{
    var error = GameService.Validate(request);
    return error is null ? Results.Ok(GameService.Run(request)) : Results.BadRequest(new { error });
});
app.MapPost("/api/compare", (RunRequest request) =>
{
    var error = GameService.Validate(request);
    if (error is null && (request.Repeats < 1 || request.Repeats > 5)) error = "Кількість повторів має бути від 1 до 5.";
    if (error is null && (long)request.Seed + request.Repeats - 1 > 1_000_000) error = "Seed разом із повторами виходить за допустиму межу.";
    return error is null ? Results.Ok(GameService.Compare(request)) : Results.BadRequest(new { error });
});

var workedExampleGate=new SemaphoreSlim(1,1);
app.MapGet("/api/examples/rastrigin/config",()=>RastriginExample.Config());
app.MapPost("/api/examples/rastrigin/run",async Task<IResult> (RastriginRequest request)=>{
    try {RastriginExample.Validate(request);}catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}
    if(!await workedExampleGate.WaitAsync(0))return Results.Json(new{error="An example is running. Please retry."},statusCode:429);
    try {return Results.Ok(await Task.Run(()=>RastriginExample.Compare(request)));}finally{workedExampleGate.Release();}
});

app.Run();
