using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using org.apache.zookeeper;

namespace ClusterCoordination;

public static class Experiment
{
    public static string ChildCommand { get; set; } = "worker";
    public static async Task<RunReport> RunAsync(RunOptions options, Func<object, Task>? publish = null, CancellationToken token = default)
    {
        options.Validate();
        var timer = Stopwatch.StartNew();
        var runId = Guid.NewGuid().ToString("N");
        var root = "/university-runs/" + runId;
        var events = new ConcurrentQueue<TraceEntry>();
        var snapshots = new List<ClusterSnapshot>();
        var children = new List<Process>();
        var processes = new Dictionary<string, Process>();
        var emitGate = new SemaphoreSlim(1, 1);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token); deadline.CancelAfter(TimeSpan.FromSeconds(85));
        var ct = deadline.Token;
        async Task Publish(object value)
        {
            if (publish is null) return;
            await emitGate.WaitAsync(ct);
            try { await publish(value); } finally { emitGate.Release(); }
        }
        void Log(string source, string kind, string message, string? node = null) => events.Enqueue(new(timer.ElapsedMilliseconds, source, kind, message, node));
        await using var runtime = await ZooKeeperRuntime.StartAsync(ct);
        Log("server", "serverStarted", "Apache ZooKeeper 3.9.7 started on loopback; real TCP sessions.");
        var client = await Coordination.ConnectAsync(runtime.Address, ct);
        try
        {
            await Coordination.InitializeAsync(client, root, ct);
            Process Start(string id, string generation)
            {
                var entry = Assembly.GetEntryAssembly()?.Location ?? throw new InvalidOperationException("Missing executable assembly.");
                var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var arg in new[] { entry, ChildCommand, "--connect", runtime.Address, "--root", root, "--name", id, "--generation", generation }) info.ArgumentList.Add(arg);
                info.Environment["DOTNET_GCHeapHardLimit"] = "4000000";
                var process = Process.Start(info) ?? throw new InvalidOperationException("Worker failed to start.");
                children.Add(process); processes[id] = process;
                process.OutputDataReceived += (_, e) =>
                {
                    if (e.Data?.StartsWith("COORD:", StringComparison.Ordinal) != true) return;
                    try
                    {
                        using var parsed = JsonDocument.Parse(e.Data[6..]); var data = parsed.RootElement;
                        Log(data.GetProperty("source").GetString()!, data.GetProperty("event").GetString()!, data.GetProperty("message").GetString()!, data.GetProperty("node").ValueKind == JsonValueKind.Null ? null : data.GetProperty("node").GetString());
                    }
                    catch (JsonException) { Log(id, "workerError", "Malformed worker trace."); }
                };
                process.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data) && events.Count < 800) Log(id, "diagnostic", e.Data.Length <= 400 ? e.Data : e.Data[..400]); };
                process.BeginOutputReadLine(); process.BeginErrorReadLine();
                Log("controller", "processStarted", $"Started {id}, PID {process.Id}, generation {generation}.");
                return process;
            }
            async Task<ClusterSnapshot> Capture(string stage, bool keep = false)
            {
                var snapshot = await SnapshotAsync(client, root, stage, timer.ElapsedMilliseconds, ct);
                if (keep) snapshots.Add(snapshot);
                await Publish(new { type = "snapshot", data = snapshot, events = events.TakeLast(100).ToArray() });
                return snapshot;
            }
            async Task<ClusterSnapshot> WaitFor(string stage, Func<ClusterSnapshot, bool> condition, int seconds = 18)
            {
                var limit = timer.Elapsed + TimeSpan.FromSeconds(seconds);
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    foreach (var process in processes.Values) if (process.HasExited && process.ExitCode != 0) throw new InvalidOperationException("Worker exited unexpectedly: " + string.Join("; ", events.Where(x => x.Event == "workerError").Select(x => x.Message)));
                    var snapshot = await Capture(stage);
                    if (condition(snapshot)) { snapshots.Add(snapshot); return snapshot; }
                    if (timer.Elapsed > limit) throw new TimeoutException("Timed out at stage " + stage);
                    await Task.Delay(150, ct);
                }
            }
            for (var n = 1; n <= 5; n++)
            {
                var id = "worker-" + n;
                Start(id, "1");
                await WaitFor("registering", x => x.Workers.Any(w => w.Id == id) && x.Nodes.Any(n => n.Path.StartsWith("/election/node-", StringComparison.Ordinal) && n.Data == id));
            }
            for (var n = 1; n <= options.Tasks; n++)
            {
                var item = new WorkItem(n, 9 + n, n <= 2 ? Math.Max(1500, options.WorkMilliseconds) : options.WorkMilliseconds);
                var path = await ZkOperations.SequentialAsync(client, root + "/tasks/queue", "task-", Coordination.Bytes(item), false, ct);
                Log("producer", "enqueued", $"Task {n}: square {item.Value}", path);
            }
            var initial = await WaitFor("initial", x => x.Workers.Length == 5 && x.Queued == options.Tasks && x.Leader == "worker-1");
            await ZkOperations.SetAsync(client, root + "/control", Coordination.Bytes(new { paused = false, eligible = new[] { "worker-1", "worker-2" }, holdInterruptedClaims = true }), ct);
            var processing = await WaitFor("processing", x => new[] { "worker-1", "worker-2" }.All(id =>
                events.Any(e => e.Source == id && e.Event == "claimed") &&
                x.Nodes.Any(n => n.Path.StartsWith("/tasks/claims/task-", StringComparison.Ordinal) && n.Kind == "ephemeral" && n.Data == id)));
            var interruptedIds = processing.Nodes.Where(n => n.Path.StartsWith("/tasks/queue/task-", StringComparison.Ordinal))
                .Select(n => JsonSerializer.Deserialize<WorkItem>(n.Data, Coordination.Json)!)
                .Where(item => item.Owner is "worker-1" or "worker-2").Select(item => item.Id).ToArray();
            foreach (var id in new[] { "worker-1", "worker-2" })
            {
                var process = processes[id];
                process.Kill(entireProcessTree: true); await process.WaitForExitAsync(ct); processes.Remove(id);
                Log("controller", "processKilled", $"Killed {id}, PID {process.Id}; ZooKeeper will expire its session, not delete it immediately.");
            }
            await ZkOperations.SetAsync(client, root + "/control", Coordination.Bytes(new { paused = false }), ct);
            var afterLoss = await WaitFor("after-loss", x => x.Workers.Length == 3 && x.Leader == "worker-3");
            await Task.Delay(450, ct);
            var restartedId = "worker-" + options.RestartWorker;
            Start(restartedId, "2");
            var afterRecovery = await WaitFor("after-recovery", x => x.Workers.Length == 4 && x.Workers.Any(w => w.Id == restartedId && w.Generation == "2"));
            var complete = await WaitFor("completed", x => x.Completed == options.Tasks && x.Queued == 0 && x.InFlight == 0, 45);
            await Task.Delay(150, ct);
            var history = events.ToArray();
            var initialPids = initial.Workers.Select(x => x.ProcessId).ToArray();
            var queueNodes = initial.Nodes.Where(x => x.Path.Contains("/tasks/queue/task-", StringComparison.Ordinal)).OrderBy(x => x.Path, StringComparer.Ordinal).ToArray();
            var checks = new[]
            {
                new Check("Five separate OS worker processes registered", initialPids.Length == 5 && initialPids.Distinct().Count() == 5),
                new Check("Registry nodes are session-owned ephemeral znodes", initial.Nodes.Count(x => x.Path.Contains("/services/workers/", StringComparison.Ordinal) && x.Kind == "ephemeral") == 5),
                new Check("Producer created at least ten persistent sequential tasks", queueNodes.Length == options.Tasks && queueNodes.All(x => x.Kind == "persistent")),
                new Check("Sequential node order matches producer task IDs", queueNodes.Select(x => JsonSerializer.Deserialize<WorkItem>(x.Data, Coordination.Json)!.Id).SequenceEqual(Enumerable.Range(1, options.Tasks))),
                new Check("Both stopped processes held a claimed task", interruptedIds.Length == 2 && new[] { "worker-1", "worker-2" }.All(id => processing.Nodes.Any(n => n.Path.StartsWith("/tasks/claims/task-", StringComparison.Ordinal) && n.Kind == "ephemeral" && n.Data == id))),
                new Check("Two forced process failures were observed", history.Count(x => x.Event == "processKilled") == 2),
                new Check("ZooKeeper removed both failed worker sessions", afterLoss.Workers.Select(x => x.Id).Order().SequenceEqual(new[] { "worker-3", "worker-4", "worker-5" })),
                new Check("Actual membership follows 5 to 3 to 4", new[] { initial.Workers.Length, afterLoss.Workers.Length, afterRecovery.Workers.Length }.SequenceEqual(new[] { 5, 3, 4 })),
                new Check("Exactly one of the stopped workers restarted", afterRecovery.Workers.Count(x => x.Generation == "2") == 1 && afterRecovery.Workers.Any(x => x.Id == restartedId)),
                new Check("Restart used a new PID and ZooKeeper session", afterRecovery.Workers.Single(x => x.Id == restartedId).ProcessId != initial.Workers.Single(x => x.Id == restartedId).ProcessId && afterRecovery.Workers.Single(x => x.Id == restartedId).Session != initial.Workers.Single(x => x.Id == restartedId).Session),
                new Check("Smallest election znode initially elected worker-1", initial.Leader == "worker-1"),
                new Check("Leadership moved to worker-3 after failure", afterLoss.Leader == "worker-3" && complete.Leader == "worker-3"),
                new Check("Worker watcher callbacks observed the membership change", history.Any(x => x.Event == "membership" && x.Source is "worker-3" or "worker-4" or "worker-5" && x.Message.StartsWith("Active workers: 3", StringComparison.Ordinal))),
                new Check("All produced tasks have a committed result", complete.Results.Length == options.Tasks),
                new Check("Every task has exactly one committed result", complete.Results.Select(x => x.Id).Distinct().Count() == options.Tasks),
                new Check("All deterministic arithmetic results are correct", complete.Results.All(x => x.Result == (9 + x.Id) * (9 + x.Id))),
                new Check("Both interrupted tasks were retried", interruptedIds.Length == 2 && interruptedIds.All(id => complete.Results.Any(x => x.Id == id && x.Attempt >= 2))),
                new Check("No tasks or claims remain after completion", complete.Queued == 0 && complete.InFlight == 0 && !complete.Nodes.Any(x => x.Path.Contains("/tasks/queue/task-", StringComparison.Ordinal) || x.Path.Contains("/tasks/claims/task-", StringComparison.Ordinal))),
                new Check("Remaining workers continued after the failure", history.Any(x => x.Event == "completed" && (x.Source is "worker-3" or "worker-4" or "worker-5") && x.Milliseconds >= history.Where(e => e.Event == "processKilled").Max(e => e.Milliseconds))),
                new Check("No worker execution errors were reported", !history.Any(x => x.Event == "workerError"))
            };
            var report = new RunReport(runId, options, "Apache ZooKeeper 3.9.7 (standalone)", "ZooKeeperNetEx 3.4.12.4", [5, 3, 4], snapshots.ToArray(), history, checks, Math.Round(timer.Elapsed.TotalSeconds, 3));
            var archive = Archive(report, runtime.Configuration);
            report = report with { ArchiveBase64 = Convert.ToBase64String(archive) };
            return report;
        }
        finally
        {
            foreach (var process in children)
            {
                if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
                process.Dispose();
            }
            await client.closeAsync();
        }
    }
    private static async Task<ClusterSnapshot> SnapshotAsync(ZooKeeper client, string root, string stage, long elapsed, CancellationToken token)
    {
        var nodes = new List<NodeInfo>();
        async Task Walk(string path, int depth)
        {
            if (depth > 5) return;
            try
            {
                var data = await Coordination.ReadAsync(() => client.getDataAsync(path), token);
                var stat = data.Stat;
                nodes.Add(new(path[root.Length..], stat.getEphemeralOwner() == 0 ? "persistent" : "ephemeral", stat.getVersion(), stat.getEphemeralOwner().ToString("x"), Encoding.UTF8.GetString(data.Data)));
                foreach (var child in (await Coordination.ReadAsync(() => client.getChildrenAsync(path), token)).Children.Order(StringComparer.Ordinal)) await Walk(path + "/" + child, depth + 1);
            }
            catch (KeeperException.NoNodeException) { }
        }
        await Walk(root, 0);
        var workerNodes = nodes.Where(x => x.Path.StartsWith("/services/workers/", StringComparison.Ordinal)).ToArray();
        var workers = workerNodes.Select(x => JsonSerializer.Deserialize<WorkerInfo>(x.Data, Coordination.Json)!).OrderBy(x => x.Id, StringComparer.Ordinal).ToArray();
        var leader = nodes.Where(x => x.Path.StartsWith("/election/node-", StringComparison.Ordinal)).OrderBy(x => x.Path, StringComparer.Ordinal).FirstOrDefault()?.Data;
        var tasks = nodes.Count(x => x.Path.StartsWith("/tasks/queue/task-", StringComparison.Ordinal));
        var claims = nodes.Count(x => x.Path.StartsWith("/tasks/claims/task-", StringComparison.Ordinal));
        var results = nodes.Where(x => x.Path.StartsWith("/tasks/results/task-", StringComparison.Ordinal)).Select(x => JsonSerializer.Deserialize<WorkResult>(x.Data, Coordination.Json)!).OrderBy(x => x.Id).ToArray();
        return new(elapsed, stage, workers, leader, Math.Max(0, tasks - claims), claims, results.Length, results, nodes.ToArray());
    }
    private static byte[] Archive(RunReport report, string config)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            void File(string name, string text) { using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)); writer.Write(text); }
            File("run.json", JsonSerializer.Serialize(report, new JsonSerializerOptions(Coordination.Json) { WriteIndented = true }));
            File("zoo.cfg", config.Replace(config.Split('\n').Single(x => x.StartsWith("dataDir=", StringComparison.Ordinal)), "dataDir=./zk-data"));
            File("results.csv", "task_id,value,result,worker,attempt\n" + string.Join('\n', report.Snapshots[^1].Results.Select(x => $"{x.Id},{x.Value},{x.Result},{x.Worker},{x.Attempt}")) + "\n");
            File("membership.csv", "stage,active,queued,in_flight,completed\n" + string.Join('\n', report.Snapshots.Select(x => $"{x.Stage},{x.Workers.Length},{x.Queued},{x.InFlight},{x.Completed}")) + "\n");
            File("README.txt", "Real Apache ZooKeeper and five separate C# worker processes. Variant 9: 5 -> 3 -> 4. The run uses an isolated standalone server. After the final snapshot, its processes and temporary server data are removed. Persistent task nodes survive worker failures during a run; this hosted demonstration does not provide storage across deployments. Task attempts may repeat; one atomic result is committed per deterministic task. Parallel completion order can differ from sequential claim order.\n");
        }
        return memory.ToArray();
    }
}
