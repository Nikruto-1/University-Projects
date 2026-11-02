using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;

namespace HdfsBatch;

public static class Program
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public const string Mode = "hdfs-streaming-csharp-local-mapreduce";

    public static async Task<int> Main(string[] args)
    {
        try
        {
            var command = args.FirstOrDefault() ?? "serve";
            if (command == "mapper") { await Streaming.MapperAsync(Console.In, Console.Out); return 0; }
            if (command == "reducer") { await Streaming.ReducerAsync(Console.In, Console.Out); return 0; }
            if (command == "--verify") return await Verification.RunAsync(args.Contains("--unit-only"));
            if (command is not ("serve" or "embedded-demo"))
                throw new ArgumentException("Commands: serve, embedded-demo, mapper, reducer, --verify [--unit-only].");

            await using var runtime = await HadoopRuntime.StartAsync();
            var service = new BatchService(runtime);
            if (command == "embedded-demo")
            {
                var result = await service.RunAsync(new RunRequest(Samples.Files));
                var json = JsonSerializer.Serialize(result, Json);
                Console.WriteLine(json);
                var output = ArgumentValue(args, "--output");
                if (output is not null) await File.WriteAllTextAsync(Path.GetFullPath(output), json);
                return 0;
            }

            var builder = WebApplication.CreateBuilder(args.Skip(1).ToArray());
            builder.WebHost.ConfigureKestrel(x => x.Limits.MaxRequestBodySize = 1024 * 1024);
            builder.Services.Configure<FormOptions>(x => x.MultipartBodyLengthLimit = 1024 * 1024);
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
                builder.WebHost.UseUrls("http://127.0.0.1:5063");
            var app = builder.Build();
            var pathBase = Environment.GetEnvironmentVariable("HDFS_PATH_BASE") ?? "/apps/hdfs-batch-processing";
            if (!string.IsNullOrEmpty(pathBase)) app.UsePathBase(pathBase);
            app.Use(async (context, next) =>
            {
                try { await next(); }
                catch (BatchValidationException ex)
                {
                    context.Response.StatusCode = 400;
                    await context.Response.WriteAsJsonAsync(new { error = ex.Message });
                }
                catch (BatchBusyException ex)
                {
                    context.Response.StatusCode = 429;
                    await context.Response.WriteAsJsonAsync(new { error = ex.Message });
                }
                catch (BadHttpRequestException ex)
                {
                    context.Response.StatusCode = ex.StatusCode;
                    await context.Response.WriteAsJsonAsync(new { error = "Invalid request body." });
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                    context.Response.StatusCode = 500;
                    await context.Response.WriteAsJsonAsync(new { error = "HDFS or MapReduce operation failed. See the server log.", detail = ex.Message });
                }
            });
            app.UseDefaultFiles();
            app.UseStaticFiles();
            app.UseRouting();
            app.MapGet("/api/config", () => new
            {
                ready = runtime.Ready, mode = Mode, hadoopVersion = HadoopRuntime.Version,
                maxFiles = BatchService.MaxFiles, maxFileBytes = BatchService.MaxFileBytes,
                samples = Samples.Files
            });
            app.MapGet("/api/verification", () => Results.File(Path.Combine(AppContext.BaseDirectory, "evidence", "test-results.json"), "application/json"));
            app.MapGet("/api/examples", () => Results.File(Path.Combine(AppContext.BaseDirectory, "evidence", "result.json"), "application/json"));
            app.MapGet("/api/runtime", () => Results.File(Path.Combine(AppContext.BaseDirectory, "evidence", "runtime.txt"), "text/plain; charset=utf-8"));
            app.MapGet("/api/health", () => Results.Json(new { status = runtime.Ready ? "ok" : "starting", ready = runtime.Ready, mode = Mode }));
            app.MapPost("/api/run", async (RunRequest request, HttpContext context) =>
                Results.Json(await service.RunAsync(request, context.RequestAborted)));
            app.MapFallbackToFile("index.html");
            await app.RunAsync();
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static string? ArgumentValue(string[] args, string key)
    {
        var i = Array.IndexOf(args, key);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}

public static class Samples
{
    public static readonly InputFile[] Files =
    [
        new("alpha.txt", "first\nsecond\nthird\n"),
        new("beta.txt", "one\n\nthree\nfour"),
        new("unicode.txt", "Привіт, HDFS!\nДругий рядок 🌍\n"),
        new("empty.txt", "")
    ];
}
