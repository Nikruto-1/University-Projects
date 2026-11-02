using System.Text.Json;
using System.Text.Json.Serialization;
using BeeProduction;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 32_768);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.MaxDepth = 32);
var app = builder.Build();
var pathBase = Environment.GetEnvironmentVariable("BEE_PATH_BASE");
if (!string.IsNullOrWhiteSpace(pathBase)) app.UsePathBase(pathBase);
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
ExperimentRunner.WarmUp();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", runtime = ExperimentRunner.Runtime, variant = 9 }));
app.MapGet("/api/config", () => Results.Ok(new
{
    variant = 9,
    implementation = "C# shared BeeProduction core",
    runtime = ExperimentRunner.Runtime,
    model = new
    {
        formula = ProfitModel.Formula, assumptions = ProfitModel.Assumptions,
        roleVariant = "N employed bees, N onlookers; every abandoned source becomes a scout. Onlooker weights are fixed after the employed phase.",
        resourceMin = 10, hoursMin = 1
    },
    defaultRun = new Settings(),
    defaultStudy = new { sources = 20, limit = 30, seed = 0, hoursMax = 16, fixedCost = 100, caps = new[] { 20, 40, 80 }, cycles = new[] { 5, 25, 100, 300 }, repeats = 10 },
    bounds = new
    {
        sources = new { min = 2, max = 100 }, iterations = new { min = 1, max = 1000 },
        limit = new { min = 1, max = 10000 }, seed = new { min = 0, max = 1_000_000_000 },
        resourceMax = new { min = 10, max = 1000 }, hoursMax = new { min = 1, max = 100 },
        fixedCost = new { min = -1_000_000, max = 1_000_000 }, repeats = new { min = 1, max = 20 },
        maxRunWork = 100_000, maxCompareWork = 500_000, maxRuns = 120
    }
}));

app.MapPost("/api/run", async (HttpContext context) =>
{
    try
    {
        var request = await Api.Read<RunRequest>(context);
        var settings = request.Settings();
        Api.Validate(settings);
        return Results.Ok(ExperimentRunner.Run(settings));
    }
    catch (Exception ex) when (Api.IsInputError(ex)) { return Api.BadRequest(ex); }
});
app.MapPost("/api/compare", async (HttpContext context) =>
{
    try
    {
        var request = await Api.Read<CompareRequest>(context);
        var basis = new Settings(Sources: request.Sources, Limit: request.Limit, Seed: request.Seed,
            HoursMax: request.HoursMax, FixedCost: request.FixedCost);
        Api.Validate(basis);
        if (request.Caps is null || request.Caps.Length is < 1 or > 4 || request.Cycles is null || request.Cycles.Length is < 1 or > 5)
            throw new ArgumentException("Choose 1–4 resource budgets and 1–5 cycle counts.");
        if (request.Caps.Distinct().Count() != request.Caps.Length || request.Cycles.Distinct().Count() != request.Cycles.Length)
            throw new ArgumentException("Resource budgets and cycle counts must be distinct.");
        if (request.Repeats is < 1 or > 20 || (long)request.Caps.Length * request.Cycles.Length * request.Repeats > 120)
            throw new ArgumentException("Use 1–20 repeats and at most 120 runs per study.");
        if ((long)request.Seed + request.Repeats - 1 > 1_000_000_000)
            throw new ArgumentException("The complete seed sequence must be at most 1000000000.");
        long work = 0;
        foreach (double cap in request.Caps)
        foreach (int cycles in request.Cycles)
        {
            Api.Validate(basis with { ResourceMax = cap, Iterations = cycles });
            work += (long)request.Sources * cycles * request.Repeats;
        }
        if (work > 500_000) throw new ArgumentException("The study exceeds the web work budget of 500000 source-cycles.");
        return Results.Ok(ExperimentRunner.Experiment(basis, request.Caps, request.Cycles, request.Repeats, request.Seed));
    }
    catch (Exception ex) when (Api.IsInputError(ex)) { return Api.BadRequest(ex); }
});
app.Run();

sealed record RunRequest
{
    public int Sources { get; init; } = 30;
    public int Iterations { get; init; } = 100;
    public int Limit { get; init; } = 30;
    public int Seed { get; init; } = 9;
    public double ResourceMax { get; init; } = 100;
    public double HoursMax { get; init; } = 16;
    public double FixedCost { get; init; } = 100;
    public Settings Settings() => new(Sources, Iterations, Limit, Seed, ResourceMax, HoursMax, FixedCost);
}
sealed record CompareRequest
{
    public int Sources { get; init; } = 20;
    public int Limit { get; init; } = 30;
    public int Seed { get; init; } = 0;
    public double HoursMax { get; init; } = 16;
    public double FixedCost { get; init; } = 100;
    public double[]? Caps { get; init; } = [20, 40, 80];
    public int[]? Cycles { get; init; } = [5, 25, 100, 300];
    public int Repeats { get; init; } = 10;
}
static class Api
{
    private static readonly JsonSerializerOptions InputOptions = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        NumberHandling = JsonNumberHandling.Strict,
        MaxDepth = 16
    };
    public static async Task<T> Read<T>(HttpContext context) where T : class
    {
        if (!context.Request.HasJsonContentType()) throw new ArgumentException("Send an application/json request body.");
        return await context.Request.ReadFromJsonAsync<T>(InputOptions)
            ?? throw new ArgumentException("A JSON request object is required.");
    }
    public static void Validate(Settings settings)
    {
        settings.Validate();
        if (settings.Sources > 100 || settings.Iterations > 1000 || settings.Limit > 10000)
            throw new ArgumentException("Web limits: sources ≤ 100, cycles ≤ 1000, limit ≤ 10000.");
        if (settings.ResourceMax > 1000 || settings.HoursMax > 100 || Math.Abs(settings.FixedCost) > 1_000_000)
            throw new ArgumentException("Web limits: resource budget ≤ 1000, equipment time ≤ 100, |fixed cost| ≤ 1000000.");
        if ((long)settings.Sources * settings.Iterations > 100_000)
            throw new ArgumentException("A web run supports at most 100000 source-cycles.");
    }
    public static bool IsInputError(Exception ex) => ex is ArgumentException or JsonException or BadHttpRequestException or NotSupportedException;
    public static IResult BadRequest(Exception ex) => Results.BadRequest(new
    {
        error = ex is JsonException ? "Invalid JSON body or unrecognized fields." : ex.Message
    });
}
