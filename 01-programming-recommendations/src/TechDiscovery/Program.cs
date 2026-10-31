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
    exampleRatings = new
    {
        users = ResourceCatalog.Profiles.Select((profile, index) => new { id = $"U{index + 1:00}", profileId = profile.Id }),
        resourceIds = ResourceCatalog.Resources.Select(resource => resource.Id),
        values = ResourceCatalog.ExampleRatings,
        assumptions = new LocalizedText(
            "Synthetic explicit ratings for seven illustrative users and thirteen learning blocks. Null means unknown, not zero. This read-only concept example is neither survey data nor input to the scoring engine; calculated scores are separate.",
            "Модельні явні оцінки семи умовних користувачів для тринадцяти навчальних блоків. Null означає невідомо, а не нуль. Це приклад концепції лише для перегляду, не опитування й не вхід алгоритму; розраховані бали подано окремо.")
    },
    defaultRequest = ResourceCatalog.DefaultRequest(),
    roadmap = new { nodes = RoadmapCatalog.Nodes, tracks = RoadmapCatalog.Tracks, foundationIds = RoadmapCatalog.FoundationIds },
    model = new
    {
        methodFamily = new LocalizedText(
            "Knowledge-based recommendations with explicit requirements and a feature-based utility score. Blending utility and popularity is not collaborative filtering.",
            "Рекомендації на основі знань і явних вимог з ознаковою функцією корисності. Змішування корисності та популярності не є колаборативною фільтрацією."),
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
