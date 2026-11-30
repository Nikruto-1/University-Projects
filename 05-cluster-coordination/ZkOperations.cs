using System.Collections.Concurrent;
using System.Text;
using org.apache.zookeeper;

namespace ClusterCoordination;

/// <summary>Recover uncertain write acknowledgements by inspecting session ownership and versions.</summary>
public static class ZkOperations
{
    private static readonly ConcurrentDictionary<string, byte> Injected = new();
    private static async Task<T> Send<T>(string key, Func<Task<T>> operation)
    {
        var result = await operation();
        if (Environment.GetEnvironmentVariable("COORDINATION_TEST_ACK_LOSS") == "1" && Injected.TryAdd(key, 0))
            throw new KeeperException.ConnectionLossException();
        return result;
    }
    public static async Task<DataResult?> MaybeAsync(ZooKeeper client, string path, CancellationToken token)
    {
        try { return await Coordination.ReadAsync(() => client.getDataAsync(path), token); }
        catch (KeeperException.NoNodeException) { return null; }
    }
    public static async Task CreatePersistentAsync(ZooKeeper client, string path, byte[] value, CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try { await Send("persistent:" + path, () => client.createAsync(path, value, ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.PERSISTENT)); return; }
            catch (KeeperException ex) when (ex is KeeperException.NodeExistsException or KeeperException.ConnectionLossException)
            {
                var data = await MaybeAsync(client, path, token);
                if (data is not null)
                {
                    if (data.Stat.getEphemeralOwner() == 0 && data.Data.AsSpan().SequenceEqual(value)) return;
                    throw new InvalidOperationException("A persistent path exists with different data: " + path);
                }
                await Task.Delay(100, token);
            }
        }
    }
    public static async Task<bool> OwnEphemeralAsync(ZooKeeper client, string path, byte[] value, CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try { await Send("ephemeral:" + path, () => client.createAsync(path, value, ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.EPHEMERAL)); return true; }
            catch (KeeperException ex) when (ex is KeeperException.NodeExistsException or KeeperException.ConnectionLossException)
            {
                var data = await MaybeAsync(client, path, token);
                if (data is not null) return data.Stat.getEphemeralOwner() == client.getSessionId() && data.Data.AsSpan().SequenceEqual(value);
                if (ex is KeeperException.NodeExistsException) return false;
                await Task.Delay(100, token);
            }
        }
    }
    public static async Task ReleaseOwnedAsync(ZooKeeper client, string path, CancellationToken token)
    {
        while (true)
        {
            var data = await MaybeAsync(client, path, token);
            if (data is null || data.Stat.getEphemeralOwner() != client.getSessionId()) return;
            try
            {
                await Send("release:" + path, async () => { await client.deleteAsync(path, data.Stat.getVersion()); return true; });
                return;
            }
            catch (KeeperException.NoNodeException) { return; }
            catch (KeeperException ex) when (ex is KeeperException.ConnectionLossException or KeeperException.BadVersionException) { await Task.Delay(100, token); }
        }
    }
    public static async Task<string> SequentialAsync(ZooKeeper client, string parent, string prefix, byte[] value, bool ephemeral, CancellationToken token)
    {
        var mode = ephemeral ? CreateMode.EPHEMERAL_SEQUENTIAL : CreateMode.PERSISTENT_SEQUENTIAL;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try { return await Send("sequence:" + parent + ":" + Convert.ToBase64String(value), () => client.createAsync(parent + "/" + prefix, value, ZooDefs.Ids.OPEN_ACL_UNSAFE, mode)); }
            catch (KeeperException.ConnectionLossException)
            {
                // Search the stable per-run identity before considering another sequential creation.
                var children = (await Coordination.ReadAsync(() => client.getChildrenAsync(parent), token)).Children.Order(StringComparer.Ordinal);
                foreach (var child in children)
                {
                    if (!child.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    var data = await MaybeAsync(client, parent + "/" + child, token);
                    if (data is not null && data.Data.AsSpan().SequenceEqual(value) && data.Stat.getEphemeralOwner() == (ephemeral ? client.getSessionId() : 0)) return parent + "/" + child;
                }
                await Task.Delay(100, token);
            }
        }
    }
    public static async Task SetAsync(ZooKeeper client, string path, byte[] value, CancellationToken token)
    {
        while (true)
        {
            var before = await Coordination.ReadAsync(() => client.getDataAsync(path), token);
            if (before.Data.AsSpan().SequenceEqual(value)) return;
            try { await Send("set:" + path + ":" + Convert.ToBase64String(value), () => client.setDataAsync(path, value, before.Stat.getVersion())); return; }
            catch (KeeperException ex) when (ex is KeeperException.ConnectionLossException or KeeperException.BadVersionException)
            {
                var after = await Coordination.ReadAsync(() => client.getDataAsync(path), token);
                if (after.Data.AsSpan().SequenceEqual(value)) return;
                if (after.Stat.getVersion() != before.Stat.getVersion()) throw new InvalidOperationException("Control data changed by a different writer.");
                await Task.Delay(100, token);
            }
        }
    }
    public static async Task<(WorkItem Item, int Version)?> ClaimAsync(ZooKeeper client, string path, string claim, string id, CancellationToken token)
    {
        var before = await Coordination.ReadAsync(() => client.getDataAsync(path), token);
        var previous = Coordination.Decode<WorkItem>(before.Data);
        var item = previous with { Attempt = previous.Attempt + 1, Owner = id };
        var version = before.Stat.getVersion();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                await Send("claim:" + path + ":" + version, () => client.multiAsync([
                    Op.check(path, version), Op.create(claim, Encoding.UTF8.GetBytes(id), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.EPHEMERAL), Op.setData(path, Coordination.Bytes(item), version)
                ]));
                return (item, version + 1);
            }
            catch (KeeperException ex) when (ex is KeeperException.ConnectionLossException or KeeperException.NodeExistsException or KeeperException.BadVersionException or KeeperException.NoNodeException)
            {
                var current = await MaybeAsync(client, path, token);
                var owner = await MaybeAsync(client, claim, token);
                if (current is null) return null;
                if (current.Stat.getVersion() == version + 1 && Coordination.Decode<WorkItem>(current.Data) == item && owner?.Stat.getEphemeralOwner() == client.getSessionId()) return (item, version + 1);
                if (ex is not KeeperException.ConnectionLossException || current.Stat.getVersion() != version || owner is not null) return null;
                await Task.Delay(100, token);
            }
        }
    }
    public static async Task<bool> CompleteAsync(ZooKeeper client, string path, string claim, string resultPath, WorkResult result, int version, CancellationToken token)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                await Send("complete:" + path + ":" + version, () => client.multiAsync([
                    Op.check(path, version), Op.create(resultPath, Coordination.Bytes(result), ZooDefs.Ids.OPEN_ACL_UNSAFE, CreateMode.PERSISTENT), Op.delete(path, version), Op.delete(claim, 0)
                ]));
                return true;
            }
            catch (KeeperException ex) when (ex is KeeperException.ConnectionLossException or KeeperException.NodeExistsException or KeeperException.BadVersionException or KeeperException.NoNodeException)
            {
                var saved = await MaybeAsync(client, resultPath, token);
                if (saved is not null) return Coordination.Decode<WorkResult>(saved.Data) == result;
                var task = await MaybeAsync(client, path, token);
                var owner = await MaybeAsync(client, claim, token);
                if (task is null || task.Stat.getVersion() != version || owner?.Stat.getEphemeralOwner() != client.getSessionId()) return false;
                if (ex is not KeeperException.ConnectionLossException) throw;
                await Task.Delay(100, token);
            }
        }
    }
}
