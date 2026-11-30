using System.Text.Json;

namespace ClusterCoordination;

public static class Program
{
    public static string? Value(string[] args, string name) { var index = Array.IndexOf(args, name); return index >= 0 && index + 1 < args.Length ? args[index + 1] : null; }
    public static async Task<int> WorkerCommand(string[] args) => await Worker.RunAsync(Value(args, "--connect") ?? throw new ArgumentException("Missing --connect"), Value(args, "--root") ?? throw new ArgumentException("Missing --root"), Value(args, "--name") ?? throw new ArgumentException("Missing --name"), Value(args, "--generation") ?? "1");
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var command = args.FirstOrDefault() ?? "serve";
            if (command == "worker") return await WorkerCommand(args);
            if (command is "run" or "verify" or "verify-recovery")
            {
                if (command == "verify-recovery") Environment.SetEnvironmentVariable("COORDINATION_TEST_ACK_LOSS", "1");
                var report = await Experiment.RunAsync(new RunOptions(int.Parse(Value(args, "--tasks") ?? "20"), int.Parse(Value(args, "--duration") ?? "700"), int.Parse(Value(args, "--restart") ?? "1")));
                var output = Value(args, "--output") ?? (command == "verify" ? "evidence/verification.json" : command == "verify-recovery" ? "evidence/ack-loss-verification.json" : "results/run.json");
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
                var proof = new { passed = report.Checks.Count(x => x.Passed), failed = report.Checks.Count(x => !x.Passed), checks = report.Checks, membership = report.Membership, report.RunId, report.ServerVersion, report.ClientVersion, report.DurationSeconds, faultInjection = command == "verify-recovery" ? "Lost acknowledgements after successful real ZooKeeper writes" : null };
                await File.WriteAllTextAsync(output, JsonSerializer.Serialize(command.StartsWith("verify", StringComparison.Ordinal) ? (object)proof : report, new JsonSerializerOptions(Coordination.Json) { WriteIndented = true }));
                if (command.StartsWith("verify", StringComparison.Ordinal)) await File.WriteAllTextAsync(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, command == "verify" ? "run.json" : "ack-loss-run.json"), JsonSerializer.Serialize(report with { ArchiveBase64 = null }, new JsonSerializerOptions(Coordination.Json) { WriteIndented = true }));
                Console.WriteLine(JsonSerializer.Serialize(proof, new JsonSerializerOptions(Coordination.Json) { WriteIndented = true }));
                return report.Checks.All(x => x.Passed) ? 0 : 1;
            }
            if (command != "serve") throw new ArgumentException("Commands: serve, run, verify, verify-recovery, worker.");
            var builder = WebApplication.CreateBuilder();
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ASPNETCORE_URLS"))) builder.WebHost.UseUrls("http://127.0.0.1:5070");
            var app = builder.Build();
            MapEndpoints(app, "/apps/cluster-coordination", Path.Combine(builder.Environment.ContentRootPath, "wwwroot"), Path.Combine(builder.Environment.ContentRootPath, "evidence"));
            await app.RunAsync(); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    public static void MapEndpoints(WebApplication app, string prefix, string staticFolder, string evidenceFolder, string workerCommand = "worker")
    {
        Experiment.ChildCommand = workerCommand;
        var routes = app.MapGroup(prefix);
        foreach (var (name, mime) in new[] { ("index.html", "text/html; charset=utf-8"), ("app.js", "text/javascript; charset=utf-8"), ("style.css", "text/css; charset=utf-8") })
        {
            var file = Path.Combine(staticFolder, name);
            routes.MapGet(name == "index.html" ? "/" : "/" + name, () => Results.File(file, mime));
        }
        var group = app.MapGroup(prefix + "/api");
        var gate = new SemaphoreSlim(1, 1);
        group.MapGet("/config", () => new { defaults = new RunOptions(), variant = 9, workers = 5, expectedMembership = new[] { 5, 3, 4 }, server = "Apache ZooKeeper 3.9.7", client = "ZooKeeperNetEx 3.4.12.4", runtime = ".NET 10", isolatedRun = true });
        group.MapGet("/health", () => new { status = "ok", mode = "real-zookeeper-separate-processes", slots = gate.CurrentCount });
        group.MapGet("/verification", () => System.IO.File.Exists(Path.Combine(evidenceFolder, "verification.json")) ? Results.File(Path.Combine(evidenceFolder, "verification.json"), "application/json") : Results.NotFound());
        group.MapPost("/run", async (RunOptions options, HttpContext context) =>
        {
            try { options.Validate(); }
            catch (ArgumentException ex) { context.Response.StatusCode = 400; await context.Response.WriteAsJsonAsync(new { error = ex.Message }); return; }
            if (!await gate.WaitAsync(0, context.RequestAborted)) { context.Response.StatusCode = 429; await context.Response.WriteAsJsonAsync(new { error = "A cluster experiment is running. Try again when it finishes." }); return; }
            try
            {
                context.Response.ContentType = "application/x-ndjson; charset=utf-8";
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers["X-Accel-Buffering"] = "no";
                var completed = await Experiment.RunAsync(options, async value =>
                {
                    await context.Response.WriteAsync(JsonSerializer.Serialize(value, Coordination.Json) + "\n", context.RequestAborted);
                    await context.Response.Body.FlushAsync(context.RequestAborted);
                }, context.RequestAborted);
                await context.Response.WriteAsync(JsonSerializer.Serialize(new { type = "result", data = completed }, Coordination.Json) + "\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Coordination experiment failed");
                if (!context.RequestAborted.IsCancellationRequested) await context.Response.WriteAsync(JsonSerializer.Serialize(new { type = "error", error = "The experiment failed. Check the server log and retry.", errorCode = ex.GetType().Name }, Coordination.Json) + "\n", context.RequestAborted);
            }
            finally { gate.Release(); }
        });
    }
}
