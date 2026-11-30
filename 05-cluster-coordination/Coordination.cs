using System.Text;
using System.Text.Json;
using org.apache.zookeeper;

namespace ClusterCoordination;

public sealed record RunOptions(int Tasks = 20, int WorkMilliseconds = 700, int RestartWorker = 1)
{
    public void Validate()
    {
        if (Tasks is < 10 or > 40) throw new ArgumentException("Task count must be between 10 and 40.");
        if (WorkMilliseconds is < 200 or > 1500) throw new ArgumentException("Task duration must be between 200 and 1500 milliseconds.");
        if (RestartWorker is not (1 or 2)) throw new ArgumentException("Restart worker 1 or 2; these are the two stopped processes.");
    }
}
public sealed record WorkItem(int Id, int Value, int Milliseconds, int Attempt = 0, string? Owner = null);
public sealed record WorkResult(int Id, int Value, int Result, string Worker, int Attempt);
public sealed record WorkerInfo(string Id, int ProcessId, string Generation, string Session);
public sealed record NodeInfo(string Path, string Kind, int Version, string Owner, string Data);
public sealed record ClusterSnapshot(long Milliseconds, string Stage, WorkerInfo[] Workers, string? Leader, int Queued, int InFlight, int Completed, WorkResult[] Results, NodeInfo[] Nodes);
public sealed record TraceEntry(long Milliseconds, string Source, string Event, string Message, string? Node = null);
public sealed record Check(string Name, bool Passed);
public sealed record RunReport(string RunId, RunOptions Options, string ServerVersion, string ClientVersion, int[] Membership, ClusterSnapshot[] Snapshots, TraceEntry[] Events, Check[] Checks, double DurationSeconds, string? ArchiveBase64 = null);

public sealed class SignalWatcher : Watcher
{
    public readonly SemaphoreSlim Signal = new(0, 100);
    public WatchedEvent? Last { get; private set; }
    public override Task process(WatchedEvent e)
    {
        Last = e;
        if (Signal.CurrentCount < 99) Signal.Release();
        return Task.CompletedTask;
    }
    public async Task WaitAsync(CancellationToken token, int milliseconds = 2000) => await Signal.WaitAsync(milliseconds, token);
}

public static class Coordination
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = false };
    public static byte[] Bytes<T>(T value) => JsonSerializer.SerializeToUtf8Bytes(value, Json);
    public static T Decode<T>(byte[] value) => JsonSerializer.Deserialize<T>(value, Json) ?? throw new InvalidDataException("Missing znode data.");
    public static async Task<T> ReadAsync<T>(Func<Task<T>> operation, CancellationToken token, Action? retry = null)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            while (true)
            {
                deadline.Token.ThrowIfCancellationRequested();
                try { return await operation().WaitAsync(deadline.Token); }
                catch (KeeperException.ConnectionLossException) { retry?.Invoke(); await Task.Delay(150, deadline.Token); }
            }
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new TimeoutException("ZooKeeper did not reconnect within ten seconds for a read operation."); }
    }
    public static async Task<ZooKeeper> ConnectAsync(string address, CancellationToken token)
    {
        var watcher = new SignalWatcher();
        var client = new ZooKeeper(address, 6000, watcher);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(12));
            while (watcher.Last?.getState() != Watcher.Event.KeeperState.SyncConnected) await watcher.WaitAsync(timeout.Token, 500);
            return client;
        }
        catch { await client.closeAsync(); throw; }
    }
    public static async Task EnsureAsync(ZooKeeper client, string path)
    {
        var current = "";
        foreach (var part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            current += "/" + part;
            try { await client.createAsync(current, [], ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.PERSISTENT); }
            catch (KeeperException.NodeExistsException) { }
        }
    }
    public static async Task DeleteTreeAsync(ZooKeeper client, string path)
    {
        try
        {
            foreach (var child in (await client.getChildrenAsync(path)).Children) await DeleteTreeAsync(client, path + "/" + child);
            await client.deleteAsync(path);
        }
        catch (KeeperException.NoNodeException) { }
    }
    public static async Task InitializeAsync(ZooKeeper client, string root)
    {
        foreach (var path in new[] { root + "/services/workers", root + "/tasks/queue", root + "/tasks/claims", root + "/tasks/results", root + "/election" }) await EnsureAsync(client, path);
        await client.createAsync(root + "/control", Bytes(new { paused = true }), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.PERSISTENT);
    }
}

public static class Worker
{
    public static async Task<int> RunAsync(string address, string root, string id, string generation)
    {
        using var lifetime = new CancellationTokenSource(TimeSpan.FromSeconds(100));
        var token = lifetime.Token;
        void Emit(string kind, string text, string? node = null) => Console.WriteLine("COORD:" + JsonSerializer.Serialize(new { source = id, @event = kind, message = text, node }, Coordination.Json));
        ZooKeeper? client = null;
        try
        {
            client = await Coordination.ConnectAsync(address, token);
            var metadata = new WorkerInfo(id, Environment.ProcessId, generation, client.getSessionId().ToString("x"));
            await client.createAsync(root + "/services/workers/" + id, Coordination.Bytes(metadata), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.EPHEMERAL);
            var election = await client.createAsync(root + "/election/node-", Encoding.UTF8.GetBytes(id), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.EPHEMERAL_SEQUENTIAL);
            Emit("registered", "Ephemeral worker registered; PID " + Environment.ProcessId, root + "/services/workers/" + id);
            var registryTask = WatchRegistryAsync(client, root, Emit, token);
            var electionTask = WatchElectionAsync(client, root, election, id, Emit, token);
            while (!token.IsCancellationRequested)
            {
                if (registryTask.IsFaulted) await registryTask;
                if (electionTask.IsFaulted) await electionTask;
                var control = await Coordination.ReadAsync(() => client.getDataAsync(root + "/control"), token, () => Emit("connectionRetry", "Transient connection loss; waiting for the existing session to reconnect."));
                using var controlJson = JsonDocument.Parse(control.Data);
                var settings = controlJson.RootElement;
                if (settings.GetProperty("paused").GetBoolean() ||
                    (settings.TryGetProperty("eligible", out var eligible) && eligible.ValueKind == JsonValueKind.Array && !eligible.EnumerateArray().Any(x => x.GetString() == id)))
                { await Task.Delay(70, token); continue; }
                var claimed = await ClaimAsync(client, root, id, token);
                if (claimed is null) { await Task.Delay(70, token); continue; }
                var (path, item, version) = claimed.Value;
                Emit("claimed", $"Task {item.Id}: attempt {item.Attempt}", path);
                await Task.Delay(item.Milliseconds, token);
                var result = new WorkResult(item.Id, item.Value, checked(item.Value * item.Value), id, item.Attempt);
                var claim = root + "/tasks/claims/" + path.Split('/')[^1];
                await client.multiAsync([
                    Op.check(path, version),
                    Op.create(root + "/tasks/results/" + path.Split('/')[^1], Coordination.Bytes(result), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.PERSISTENT),
                    Op.delete(path, version), Op.delete(claim, 0)
                ]);
                Emit("completed", $"Task {item.Id}: {item.Value}² = {result.Result}", path);
            }
            await Task.WhenAll(registryTask, electionTask);
            return 0;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return 0; }
        catch (Exception ex) { Emit("workerError", ex.GetType().Name + ": " + ex.Message); return 1; }
        finally { lifetime.Cancel(); if (client is not null) await client.closeAsync(); }
    }
    private static async Task<(string Path, WorkItem Item, int Version)?> ClaimAsync(ZooKeeper client, string root, string id, CancellationToken token)
    {
        var lockPath = root + "/claim-lock";
        try { await client.createAsync(lockPath, Encoding.UTF8.GetBytes(id), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.EPHEMERAL); }
        catch (KeeperException.NodeExistsException) { return null; }
        try
        {
            var pending = (await Coordination.ReadAsync(() => client.getChildrenAsync(root + "/tasks/queue"), token)).Children.Order(StringComparer.Ordinal);
            foreach (var name in pending)
            {
                try
                {
                var path = root + "/tasks/queue/" + name;
                var claim = root + "/tasks/claims/" + name;
                if (await Coordination.ReadAsync(() => client.existsAsync(claim), token) is not null) continue;
                var data = await Coordination.ReadAsync(() => client.getDataAsync(path), token);
                var item = Coordination.Decode<WorkItem>(data.Data);
                item = item with { Attempt = item.Attempt + 1, Owner = id };
                await client.multiAsync([
                    Op.check(path, data.Stat.getVersion()),
                    Op.create(claim, Encoding.UTF8.GetBytes(id), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.EPHEMERAL),
                    Op.setData(path, Coordination.Bytes(item), data.Stat.getVersion())
                ]);
                return (path, item, data.Stat.getVersion() + 1);
                }
                catch (KeeperException.NoNodeException) { }
            }
            return null;
        }
        finally { try { await client.deleteAsync(lockPath); } catch (KeeperException.NoNodeException) { } }
    }
    private static async Task WatchRegistryAsync(ZooKeeper client, string root, Action<string, string, string?> emit, CancellationToken token)
    {
        var watcher = new SignalWatcher();
        string? last = null;
        while (!token.IsCancellationRequested)
        {
            var children = (await Coordination.ReadAsync(() => client.getChildrenAsync(root + "/services/workers", watcher), token)).Children.Order(StringComparer.Ordinal).ToArray();
            var joined = string.Join(", ", children);
            if (joined != last) { emit("membership", $"Active workers: {children.Length} [{joined}]", root + "/services/workers"); last = joined; }
            await watcher.WaitAsync(token);
        }
    }
    private static async Task WatchElectionAsync(ZooKeeper client, string root, string mine, string id, Action<string, string, string?> emit, CancellationToken token)
    {
        var watcher = new SignalWatcher();
        string? lastLeader = null;
        var name = mine.Split('/')[^1];
        while (!token.IsCancellationRequested)
        {
            try
            {
            var ordered = (await Coordination.ReadAsync(() => client.getChildrenAsync(root + "/election"), token)).Children.Order(StringComparer.Ordinal).ToArray();
            var index = Array.IndexOf(ordered, name);
            if (index < 0) throw new InvalidOperationException("Election node disappeared; this worker must stop.");
            var leader = Encoding.UTF8.GetString((await Coordination.ReadAsync(() => client.getDataAsync(root + "/election/" + ordered[0]), token)).Data);
            if (lastLeader != leader) { emit(leader == id ? "leader" : "follower", "Leader: " + leader, root + "/election/" + ordered[0]); lastLeader = leader; }
            if (index > 0)
            {
                if (await Coordination.ReadAsync(() => client.existsAsync(root + "/election/" + ordered[index - 1], watcher), token) is null) continue;
            }
            await watcher.WaitAsync(token);
            }
            catch (KeeperException.NoNodeException) { await Task.Delay(40, token); }
        }
    }
}
