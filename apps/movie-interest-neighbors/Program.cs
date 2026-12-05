using System.Text.Json;

namespace InterestNeighbors;

public static class Program
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var command = args.FirstOrDefault() ?? "serve";
#if COORDINATION_HOST
            if (command == "coordination-worker") return await ClusterCoordination.Program.WorkerCommand(args);
#endif
            var folder = Value(args, "--data") ?? Environment.GetEnvironmentVariable("INTEREST_DATA_DIR") ?? Path.Combine(AppContext.BaseDirectory, "data");
            if (command == "prepare") { await MovieDataset.PrepareAsync(folder, Value(args, "--archive")); Console.WriteLine("Verified official MovieLens 100K files prepared."); return 0; }
            var data = MovieDataset.Load(folder);
            if (command != "serve")
            {
                object result = command switch
                {
                    "--verify" => Verification.Run(data, folder),
                    "analyze" => Analytics.Analyze(data, new(Int(args, "--user", 42), Int(args, "--rating", 4), Int(args, "--common", 5), Int(args, "--k", 10), Int(args, "--partitions", 4))),
                    "experiment" => Experiments.Run(data, Int(args, "--repeats", 3)),
                    _ => throw new ArgumentException("Commands: prepare, serve, analyze, experiment, --verify.")
                };
                var json = JsonSerializer.Serialize(result, Json);
                if (Value(args, "--output") is { } output)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
                    await File.WriteAllTextAsync(output, json);
                }
                Console.WriteLine(json); return 0;
            }
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.ConfigureKestrel(x => x.Limits.MaxRequestBodySize = 16_000_000);
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS"))) builder.WebHost.UseUrls("http://127.0.0.1:5064");
            var app = builder.Build();
            app.UsePathBase(Environment.GetEnvironmentVariable("INTEREST_PATH_BASE") ?? "/apps/movie-interest-neighbors");
            app.Use(async (context, next) =>
            {
                try { await next(); }
                catch (ArgumentException ex) { context.Response.StatusCode = 400; await context.Response.WriteAsJsonAsync(new { error = ex.Message }); }
                catch (BusyException) { context.Response.StatusCode = 429; await context.Response.WriteAsJsonAsync(new { error = "An analysis is running. Try again after it finishes." }); }
                catch (BadHttpRequestException ex) { context.Response.StatusCode = ex.StatusCode; await context.Response.WriteAsJsonAsync(new { error = "Invalid JSON request." }); }
                catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
                catch (Exception ex) { Console.Error.WriteLine(ex); context.Response.StatusCode = 500; await context.Response.WriteAsJsonAsync(new { error = "Analysis failed. See the server log." }); }
            });
            app.UseDefaultFiles(); app.UseStaticFiles(); app.UseRouting();
#if PORTFOLIO_HOST
            LoanPortfolioEtl.Program.MapEndpoints(app,"/apps/loan-portfolio-etl",Path.Combine(AppContext.BaseDirectory,"portfolio-wwwroot"),Path.Combine(AppContext.BaseDirectory,"portfolio-evidence"));
#endif
#if SENSOR_HOST
            SensorAnalytics.Program.MapEndpoints(app,"/apps/iot-sensor-analytics",Path.Combine(AppContext.BaseDirectory,"sensor-wwwroot"),Path.Combine(AppContext.BaseDirectory,"sensor-evidence"));
#endif
#if RETAIL_HOST
            RetailCategoryAnalytics.Program.MapEndpoints(app,"/apps/retail-category-analytics",Path.Combine(AppContext.BaseDirectory,"retail-wwwroot"),Path.Combine(AppContext.BaseDirectory,"retail-evidence"));
#endif
#if COORDINATION_HOST
            ClusterCoordination.Program.MapEndpoints(app,"/apps/cluster-coordination",Path.Combine(AppContext.BaseDirectory,"coordination-wwwroot"),Path.Combine(AppContext.BaseDirectory,"coordination-evidence"),"coordination-worker");
#endif
#if TRADE_HOST
            TradeVisualAnalytics.Program.MapEndpoints(app,"/apps/trade-visual-analytics",Path.Combine(AppContext.BaseDirectory,"trade-wwwroot"),Path.Combine(AppContext.BaseDirectory,"trade-data"));
#endif
#if RATINGS_HOST
            StoreRatingAnalytics.Program.MapEndpoints(app,"/apps/store-rating-analytics",Path.Combine(AppContext.BaseDirectory,"rating-wwwroot"),Path.Combine(AppContext.BaseDirectory,"rating-evidence"));
#endif
#if ROBOT_HOST
            RobotPathAnnealing.Program.MapEndpoints(app,"/apps/robot-path-annealing",Path.Combine(AppContext.BaseDirectory,"robot-wwwroot"),Path.Combine(AppContext.BaseDirectory,"robot-evidence"));
#endif
#if IMMUNE_HOST
            ImmuneProjection.Program.MapEndpoints(app,"/apps/immune-dimensionality",Path.Combine(AppContext.BaseDirectory,"immune-wwwroot"),Path.Combine(AppContext.BaseDirectory,"immune-data"),Path.Combine(AppContext.BaseDirectory,"immune-evidence"));
#endif
#if MARKET_HOST
            HybridMarketForecast.Program.MapEndpoints(app,"/apps/hybrid-market-forecasting",Path.Combine(AppContext.BaseDirectory,"market-wwwroot"),Path.Combine(AppContext.BaseDirectory,"market-data"),Path.Combine(AppContext.BaseDirectory,"market-evidence"));
#endif
#if LOGISTICS_HOST
            LogisticsRouting.Program.MapEndpoints(app,"/apps/logistics-routing",Path.Combine(AppContext.BaseDirectory,"logistics-wwwroot"),Path.Combine(AppContext.BaseDirectory,"logistics-data"),Path.Combine(AppContext.BaseDirectory,"logistics-evidence"));
#endif
#if BEHAVIOR_HOST
            RetailBehavior.Program.MapEndpoints(app,"/apps/retail-behavior",Path.Combine(AppContext.BaseDirectory,"behavior-wwwroot"),Path.Combine(AppContext.BaseDirectory,"behavior-data"),Path.Combine(AppContext.BaseDirectory,"behavior-evidence"));
#endif
#if PATHWAY_HOST
            Pathway.Web.Program.MapEndpoints(app,"/apps/learning-paths",Path.Combine(AppContext.BaseDirectory,"pathway-wwwroot"),Path.Combine(AppContext.BaseDirectory,"pathway-data"),Path.Combine(AppContext.BaseDirectory,"pathway-evidence"),Path.Combine(AppContext.BaseDirectory,"pathway-notebooks"));
#endif
#if VIDEO_RANKING_HOST
            VideoRanking.Web.Program.MapEndpoints(app,"/apps/video-content-ranking",Path.Combine(AppContext.BaseDirectory,"video-wwwroot"),Path.Combine(AppContext.BaseDirectory,"video-data"),Path.Combine(AppContext.BaseDirectory,"video-evidence"));
#endif
            CarCompass.HostedEndpoints.MapCarCompass(app, "/apps/car-compass", Path.Combine(AppContext.BaseDirectory, "car-compass"));
            var gate = new SemaphoreSlim(1, 1);
            async Task<T> Exclusive<T>(Func<T> operation, CancellationToken token)
            {
                if (!await gate.WaitAsync(0, token)) throw new BusyException();
                try { return await Task.Run(operation, token); } finally { gate.Release(); }
            }
            app.MapGet("/api/config", () => new { dataset = data.Info, users = data.Users, defaults = new AnalysisRequest(), mode = "csharp-mapreduce-plinq-movielens-100k", logicalProcessors = Environment.ProcessorCount,
                runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription });
            app.MapGet("/api/health", () => new { status = "ok", ratings = data.Ratings.Length });
            app.MapGet("/api/verification", () => Results.File(Path.Combine(AppContext.BaseDirectory, "evidence", "verification.json"), "application/json"));
            app.MapPost("/api/analyze", async (AnalysisRequest input, HttpContext context) => Results.Json(await Exclusive(() => Analytics.Analyze(data, input), context.RequestAborted)));
            app.MapPost("/api/experiment", async (ExperimentRequest input, HttpContext context) => Results.Json(await Exclusive(() => Experiments.Run(data, input.Repeats, context.RequestAborted), context.RequestAborted)));
            app.MapPost("/api/experiment/chunk", async (ExperimentChunkRequest input, HttpContext context) =>
            {
                if (input.RatingThreshold.HasValue == input.Partitions.HasValue) throw new ArgumentException("Choose a rating or a partition chunk.");
                return Results.Json(await Exclusive(() => Experiments.Run(data, input.Repeats, context.RequestAborted, input.RatingThreshold, input.Partitions), context.RequestAborted));
            });
            app.MapFallbackToFile("index.html");
            await app.RunAsync(); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    private static string? Value(string[] args, string key) { var i = Array.IndexOf(args, key); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
    private static int Int(string[] args, string key, int fallback) => Value(args, key) is { } value ? int.Parse(value, System.Globalization.CultureInfo.InvariantCulture) : fallback;
}
public sealed record ExperimentRequest(int Repeats = 2);
public sealed record ExperimentChunkRequest(int? RatingThreshold = null, int? Partitions = null, int Repeats = 3);
public sealed class BusyException : Exception;
