using System.Text.Json;
using System.Text.Json.Serialization;
using TechDiscovery;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = ApiInput.MaxBodyBytes);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.MaxDepth = 32;
});
builder.Services.AddSingleton<RecommendationEngine>();
builder.Services.AddSingleton<RoadmapService>();
var app = builder.Build();
var pathBase = Environment.GetEnvironmentVariable("TECH_PATH_BASE");
if (!string.IsNullOrWhiteSpace(pathBase)) app.UsePathBase(pathBase);
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", schemaVersion = 2, implementation = "C# / ASP.NET Core" }));
app.MapGet("/api/config", () => Results.Ok(new
{
    schemaVersion = 2,
    categories = ResourceCatalog.Categories,
    profiles = ResourceCatalog.Profiles,
    preferenceMatrix = ResourceCatalog.PreferenceMatrix,
    resources = ResourceCatalog.Resources,
    defaultRequest = ResourceCatalog.DefaultRequest(),
    roadmap = new { nodes = RoadmapCatalog.Nodes, tracks = RoadmapCatalog.Tracks, foundationIds = RoadmapCatalog.FoundationIds },
    model = new
    {
        priorWeight = ResourceCatalog.PriorWeight,
        globalPrior = ResourceCatalog.GlobalPrior,
        preferenceMin = 1, preferenceMax = 5,
        assumptions = new LocalizedText(
            "Author-curated C# learning blocks and roadmap order. Preferences and popularity votes are synthetic teaching examples, not survey results. Official documentation is linked from each roadmap topic.",
            "Авторські навчальні блоки C# і порядок roadmap. Переваги й голоси популярності є модельними прикладами, а не результатами опитування. Кожна тема містить посилання на офіційну документацію."),
        scoreMeaning = new LocalizedText("Ranking affinity from 0 to 1, not a probability of learning success.", "Відповідність для ранжування від 0 до 1, а не ймовірність успішного навчання.")
    }
}));
app.MapPost("/api/recommend", async (HttpContext context, RecommendationEngine engine) =>
{
    try
    {
        var request = await ApiInput.Read<RecommendationRequest>(context.Request);
        return Results.Ok(engine.Recommend(request));
    }
    catch (Exception exception) when (exception is JsonException or ArgumentException or BadHttpRequestException)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});
app.MapPost("/api/roadmap", async (HttpContext context, RoadmapService service) =>
{
    try
    {
        var request = await ApiInput.Read<RoadmapRequest>(context.Request);
        return Results.Ok(service.Evaluate(request));
    }
    catch (Exception exception) when (exception is JsonException or ArgumentException or BadHttpRequestException)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});
app.Run();
