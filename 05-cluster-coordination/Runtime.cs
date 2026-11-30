using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace ClusterCoordination;

public sealed class ZooKeeperRuntime : IAsyncDisposable
{
    private readonly Process process;
    private readonly string directory;
    private readonly List<string> log = [];
    public string Address { get; }
    public string Configuration { get; }
    private ZooKeeperRuntime(Process process, string directory, string address, string configuration)
    { this.process = process; this.directory = directory; Address = address; Configuration = configuration; }
    public static async Task<ZooKeeperRuntime> StartAsync(CancellationToken token)
    {
        var home = Environment.GetEnvironmentVariable("ZOOKEEPER_HOME") ?? "/opt/zookeeper";
        var java = Environment.GetEnvironmentVariable("JAVA_EXECUTABLE") ?? (Environment.GetEnvironmentVariable("JAVA_HOME") is { } j ? Path.Combine(j, "bin", OperatingSystem.IsWindows() ? "java.exe" : "java") : "java");
        if (!Directory.Exists(Path.Combine(home, "lib"))) throw new InvalidOperationException("Set ZOOKEEPER_HOME to the extracted Apache ZooKeeper 3.9.7 binary distribution.");
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start(); var port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
        var directory = Path.Combine(Path.GetTempPath(), "university-coordination", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var data = Path.Combine(directory, "data"); Directory.CreateDirectory(data);
        var config = $"tickTime=500\ndataDir={data.Replace('\\', '/')}\nclientPort={port}\nclientPortAddress=127.0.0.1\nminSessionTimeout=2000\nmaxSessionTimeout=10000\nadmin.enableServer=false\nmaxClientCnxns=40\nautopurge.snapRetainCount=3\nautopurge.purgeInterval=1\n";
        await File.WriteAllTextAsync(Path.Combine(directory, "zoo.cfg"), config, token);
        var info = new ProcessStartInfo(java) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in new[] { "-Xms32m", "-Xmx128m", "-Dzookeeper.admin.enableServer=false", "-Dzookeeper.nio.numSelectorThreads=1", "-Dzookeeper.nio.numWorkerThreads=2", "-Dzookeeper.jmx.log4j.disable=true", "-cp", Path.Combine(home, "conf") + Path.PathSeparator + Path.Combine(home, "lib", "*"), "org.apache.zookeeper.server.quorum.QuorumPeerMain", Path.Combine(directory, "zoo.cfg") }) info.ArgumentList.Add(arg);
        var process = Process.Start(info) ?? throw new InvalidOperationException("Unable to start ZooKeeper.");
        var runtime = new ZooKeeperRuntime(process, directory, "127.0.0.1:" + port, config);
        void Capture(object _, DataReceivedEventArgs e) { if (e.Data is not null) lock (runtime.log) { if (runtime.log.Count < 150) runtime.log.Add(e.Data); } }
        process.OutputDataReceived += Capture; process.ErrorDataReceived += Capture;
        process.BeginOutputReadLine(); process.BeginErrorReadLine();
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(TimeSpan.FromSeconds(20));
            while (true)
            {
                timeout.Token.ThrowIfCancellationRequested();
                if (process.HasExited) throw new InvalidOperationException("ZooKeeper stopped: " + string.Join('\n', runtime.log.TakeLast(12)));
                try { using var probe = new TcpClient(); await probe.ConnectAsync(IPAddress.Loopback, port, timeout.Token); break; }
                catch (SocketException) { await Task.Delay(100, timeout.Token); }
            }
            return runtime;
        }
        catch { await runtime.DisposeAsync(); throw; }
    }
    public async ValueTask DisposeAsync()
    {
        if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
        process.Dispose();
        var expected = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "university-coordination")) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(directory);
        if (!target.StartsWith(expected, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Unsafe temporary path.");
        try { Directory.Delete(target, recursive: true); } catch (IOException) { }
    }
}
