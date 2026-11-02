using PavilionPlanner;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.MaxDepth = 32);
var app = builder.Build();
var pathBase = Environment.GetEnvironmentVariable("PAVILION_PATH_BASE");
if (!string.IsNullOrWhiteSpace(pathBase)) app.UsePathBase(pathBase);

// The first request warms both methods before any measured execution.
app.Use(async (context, next) =>
{
    AntService.EnsureWarmed();
    await next(context);
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

app.MapGet("/api/config", () => Results.Ok(AntService.Config()));
app.MapGet("/api/layout", (int? count, int? seed) =>
{
    var pointCount = count ?? 12;
    var layoutSeed = seed ?? 9;
    if (pointCount is < 3 or > 40)
        return Results.BadRequest(new { error = "Кількість точок має бути від 3 до 40." });
    if (layoutSeed is < 0 or > 1_000_000)
        return Results.BadRequest(new { error = "Seed має бути від 0 до 1 000 000." });
    return Results.Ok(AntService.GenerateLayout(pointCount, layoutSeed));
});
app.MapPost("/api/run", (RunRequest? request) =>
{
    var error = AntService.Validate(request);
    return error is null ? Results.Ok(AntService.Run(request!)) : Results.BadRequest(new { error });
});
app.MapPost("/api/compare", (RunRequest? request) =>
{
    var error = AntService.Validate(request);
    if (error is null && (long)request!.Seed + request.Repeats - 1 > 1_000_000)
        error = "Seed разом із повторами виходить за допустиму межу.";
    return error is null ? Results.Ok(AntService.Compare(request!)) : Results.BadRequest(new { error });
});

app.Run();
