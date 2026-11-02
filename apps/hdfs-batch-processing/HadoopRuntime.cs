using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

namespace HdfsBatch;

public sealed class HadoopRuntime : IAsyncDisposable
{
    public const string Version = "3.3.6";
    public string Workspace { get; }
    public string ConfigDirectory { get; }
    public string HdfsUri => $"hdfs://127.0.0.1:{RpcPort}";
    public int RpcPort { get; }
    public int HttpPort { get; }
    public int DataHttpPort { get; }
    public bool Ready { get; private set; }
    public HdfsClient Hdfs { get; }
    private readonly string vendorDirectory;
    private readonly List<LoggedProcess> daemons = [];

    private HadoopRuntime(string workspace, string vendor)
    {
        Workspace = workspace;
        vendorDirectory = vendor;
        ConfigDirectory = Path.Combine(workspace, "conf");
        RpcPort = FreePort(); HttpPort = FreePort(); DataHttpPort = FreePort();
        Hdfs = new HdfsClient(HttpPort, DataHttpPort);
    }

    public static async Task<HadoopRuntime> StartAsync(CancellationToken token = default)
    {
        var vendor = Path.GetFullPath(Environment.GetEnvironmentVariable("HADOOP_VENDOR_DIR") ?? Path.Combine(AppContext.BaseDirectory, "vendor"));
        if (!Directory.Exists(vendor) || !Directory.EnumerateFiles(vendor, "hadoop-hdfs-3.3.6.jar").Any() ||
            !Directory.EnumerateFiles(vendor, "hadoop-streaming-3.3.6.jar").Any())
            throw new FileNotFoundException("Stock Hadoop 3.3.6 vendor jars are missing. Run the Maven dependency-copy command in README.md or build the Docker image.");
        var root = Path.GetFullPath(Environment.GetEnvironmentVariable("HDFS_WORKSPACE") ?? Path.Combine(AppContext.BaseDirectory, "runtime"));
        Directory.CreateDirectory(root);
        // Every instance receives fresh paths. Formatting is never performed against existing storage.
        var workspace = Path.Combine(root, "instance-" + Guid.NewGuid().ToString("N"));
        if (Directory.Exists(workspace)) throw new IOException("Runtime instance already exists.");
        Directory.CreateDirectory(workspace);
        var runtime = new HadoopRuntime(workspace, vendor);
        try
        {
            runtime.WriteConfiguration();
            await using (var format = runtime.StartJava("format", 256,
                "org.apache.hadoop.hdfs.server.namenode.NameNode", "-format", "-nonInteractive", "-clusterid", "course-" + Guid.NewGuid().ToString("N")))
            {
                var exit = await format.WaitAsync(TimeSpan.FromSeconds(60), token);
                if (exit != 0) throw new IOException("NameNode format failed. " + await format.TailAsync());
            }
            runtime.daemons.Add(runtime.StartJava("namenode", 256, "org.apache.hadoop.hdfs.server.namenode.NameNode"));
            runtime.daemons.Add(runtime.StartJava("datanode", 128, "org.apache.hadoop.hdfs.server.datanode.DataNode"));
            await runtime.WaitForClusterAsync(token);
            runtime.Ready = true;
            Console.Error.WriteLine($"Private Hadoop {Version}: {runtime.HdfsUri}; 1 live DataNode; replication 1. Logs: {workspace}");
            return runtime;
        }
        catch { await runtime.DisposeAsync(); throw; }
    }

    private void WriteConfiguration()
    {
        Directory.CreateDirectory(ConfigDirectory);
        // Maven jars omit Hadoop's static admin pages. Jetty still needs resource roots;
        // WebHDFS and JMX servlets are registered by the stock daemon classes.
        foreach (var app in new[] { "hdfs", "datanode", "static" })
            Directory.CreateDirectory(Path.Combine(ConfigDirectory, "webapps", app));
        File.WriteAllText(Path.Combine(ConfigDirectory, "hosts"), "127.0.0.1 localhost " + Environment.MachineName + "\n");
        Directory.CreateDirectory(Path.Combine(Workspace, "tmp"));
        WriteXml("core-site.xml", new()
        {
            ["fs.defaultFS"] = HdfsUri,
            ["hadoop.tmp.dir"] = Path.Combine(Workspace, "tmp"),
            ["hadoop.security.authentication"] = "simple",
            ["io.file.buffer.size"] = "65536"
        });
        WriteXml("hdfs-site.xml", new()
        {
            ["dfs.namenode.name.dir"] = new Uri(Path.Combine(Workspace, "namenode")).AbsoluteUri,
            ["dfs.datanode.data.dir"] = new Uri(Path.Combine(Workspace, "datanode")).AbsoluteUri,
            ["dfs.namenode.rpc-address"] = $"127.0.0.1:{RpcPort}",
            ["dfs.namenode.http-address"] = $"127.0.0.1:{HttpPort}",
            ["dfs.namenode.rpc-bind-host"] = "127.0.0.1",
            ["dfs.namenode.http-bind-host"] = "127.0.0.1",
            ["dfs.datanode.address"] = $"127.0.0.1:{FreePort()}",
            ["dfs.datanode.ipc.address"] = $"127.0.0.1:{FreePort()}",
            ["dfs.datanode.http.address"] = $"127.0.0.1:{DataHttpPort}",
            ["dfs.datanode.hostname"] = "127.0.0.1",
            ["dfs.client.use.datanode.hostname"] = "true",
            ["dfs.datanode.use.datanode.hostname"] = "true",
            ["dfs.replication"] = "1",
            ["dfs.blocksize"] = "1048576",
            ["dfs.permissions.enabled"] = "false",
            ["dfs.webhdfs.enabled"] = "true",
            ["dfs.namenode.safemode.threshold-pct"] = "0",
            ["dfs.namenode.safemode.min.datanodes"] = "1",
            ["dfs.namenode.safemode.extension"] = "0",
            ["dfs.namenode.handler.count"] = "2",
            ["dfs.datanode.handler.count"] = "2",
            ["dfs.datanode.max.transfer.threads"] = "8",
            ["dfs.datanode.failed.volumes.tolerated"] = "0",
            ["dfs.namenode.fs-limits.min-block-size"] = "1048576"
        });
        WriteXml("mapred-site.xml", new()
        {
            ["mapreduce.framework.name"] = "local",
            ["mapreduce.jobtracker.address"] = "local",
            ["mapreduce.cluster.local.dir"] = Path.Combine(Workspace, "mapred-local"),
            ["mapreduce.jobtracker.staging.root.dir"] = Path.Combine(Workspace, "staging"),
            ["mapreduce.local.map.tasks.maximum"] = "1",
            ["mapreduce.local.reduce.tasks.maximum"] = "1",
            ["mapreduce.job.reduces"] = "1",
            ["mapreduce.task.io.sort.mb"] = "16"
        });
        File.WriteAllText(Path.Combine(ConfigDirectory, "log4j.properties"),
            "log4j.rootLogger=INFO,console\nlog4j.appender.console=org.apache.log4j.ConsoleAppender\nlog4j.appender.console.target=System.err\nlog4j.appender.console.layout=org.apache.log4j.PatternLayout\nlog4j.appender.console.layout.ConversionPattern=%d{ISO8601} %-5p %c: %m%n\n");
    }

    private void WriteXml(string file, Dictionary<string, string> properties) =>
        new XDocument(new XElement("configuration", properties.Select(x =>
            new XElement("property", new XElement("name", x.Key), new XElement("value", x.Value)))))
            .Save(Path.Combine(ConfigDirectory, file));

    public LoggedProcess StartJava(string logName, int memoryMb, params string[] arguments)
    {
        var javaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        var java = string.IsNullOrEmpty(javaHome) ? "java" : Path.Combine(javaHome, "bin", OperatingSystem.IsWindows() ? "java.exe" : "java");
        var info = new ProcessStartInfo(java) { WorkingDirectory = Workspace, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[]
        {
            "-Xms32m", $"-Xmx{memoryMb}m", "-XX:ActiveProcessorCount=2", "-Djava.net.preferIPv4Stack=true",
            "-Djava.io.tmpdir=" + Path.Combine(Workspace, "tmp"), "-Dhadoop.home.dir=" + Workspace,
            "-Djdk.net.hosts.file=" + Path.Combine(ConfigDirectory, "hosts"),
            "-cp", ConfigDirectory + Path.PathSeparator + Path.Combine(vendorDirectory, "*")
        }.Concat(arguments)) info.ArgumentList.Add(argument);
        info.Environment["HADOOP_CONF_DIR"] = ConfigDirectory;
        info.Environment["HADOOP_USER_NAME"] = "student";
        return LoggedProcess.Start(info, Path.Combine(Workspace, logName));
    }

    public async Task<JobRun> RunStreamingAsync(string inputPath, string outputPath, CancellationToken token)
    {
        var assembly = Assembly.GetExecutingAssembly().Location;
        if (assembly.Contains('"') || assembly.Contains('\n') || assembly.Contains('\r')) throw new IOException("Invalid application assembly path.");
        var mapper = "dotnet \"" + assembly + "\" mapper";
        var reducer = "dotnet \"" + assembly + "\" reducer";
        var logName = "streaming-" + Guid.NewGuid().ToString("N");
        await using var process = StartJava(logName, 256, "org.apache.hadoop.streaming.HadoopStreaming",
            "-D", "fs.defaultFS=" + HdfsUri,
            "-D", "mapreduce.framework.name=local",
            "-D", "mapreduce.job.reduces=1",
            "-D", "mapreduce.local.map.tasks.maximum=1",
            "-D", "mapreduce.local.reduce.tasks.maximum=1",
            "-D", "mapreduce.task.io.sort.mb=16",
            "-D", "mapreduce.job.name=CSharp-HDFS-batch-line-count",
            "-input", HdfsUri + inputPath,
            "-output", HdfsUri + outputPath,
            "-mapper", mapper, "-reducer", reducer,
            "-cmdenv", "HDFS_INPUT_ROOT=" + inputPath);
        var exit = await process.WaitAsync(TimeSpan.FromMinutes(3), token);
        var log = await process.ReadLogsAsync();
        if (exit != 0) throw new IOException("Hadoop Streaming job failed. " + log[^Math.Min(log.Length, 12000)..]);
        return JobRun.FromLog(log);
    }

    private async Task WaitForClusterAsync(CancellationToken token)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromSeconds(90))
        {
            token.ThrowIfCancellationRequested();
            foreach (var process in daemons)
                if (process.HasExited)
                {
                    await process.WaitAsync(TimeSpan.FromSeconds(10), token);
                    throw new IOException("Hadoop daemon exited: " + await process.TailAsync());
                }
            try
            {
                var json = await http.GetByteArrayAsync($"http://127.0.0.1:{HttpPort}/jmx?qry=Hadoop:service=NameNode,name=NameNodeInfo", token);
                using var doc = JsonDocument.Parse(json);
                var bean = doc.RootElement.GetProperty("beans")[0];
                using var nodes = JsonDocument.Parse(bean.GetProperty("LiveNodes").GetString() ?? "{}");
                var safeMode = bean.GetProperty("Safemode").GetString() ?? "";
                if (nodes.RootElement.EnumerateObject().Count() == 1 && string.IsNullOrEmpty(safeMode)) return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or IndexOutOfRangeException) { }
            await Task.Delay(350, token);
        }
        throw new TimeoutException("Private NameNode/DataNode did not become ready. Logs: " + Workspace);
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    public async ValueTask DisposeAsync()
    {
        Ready = false;
        foreach (var process in daemons.AsEnumerable().Reverse()) await process.DisposeAsync();
        Hdfs.Dispose();
    }
}

public sealed class LoggedProcess : IAsyncDisposable
{
    private readonly Process process;
    private readonly Task stdoutTask;
    private readonly Task stderrTask;
    private readonly string prefix;
    private LoggedProcess(Process process, string prefix)
    {
        this.process = process; this.prefix = prefix;
        stdoutTask = CopyAsync(process.StandardOutput.BaseStream, prefix + ".stdout.log");
        stderrTask = CopyAsync(process.StandardError.BaseStream, prefix + ".stderr.log");
    }
    public bool HasExited => process.HasExited;
    public static LoggedProcess Start(ProcessStartInfo info, string prefix) => new(Process.Start(info) ?? throw new IOException("Process failed to start."), prefix);
    private static async Task CopyAsync(Stream input, string file)
    {
        await using var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite, 4096, FileOptions.Asynchronous);
        await input.CopyToAsync(output);
    }
    public async Task<int> WaitAsync(TimeSpan timeout, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(timeout);
        try { await process.WaitForExitAsync(deadline.Token); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(true);
            await process.WaitForExitAsync();
            await Task.WhenAll(stdoutTask, stderrTask);
            if (token.IsCancellationRequested) throw;
            throw new TimeoutException("Hadoop process exceeded its time limit. Logs: " + prefix);
        }
        await Task.WhenAll(stdoutTask, stderrTask);
        return process.ExitCode;
    }
    public async Task<string> ReadLogsAsync() => await ReadSharedAsync(prefix + ".stdout.log") + "\n" + await ReadSharedAsync(prefix + ".stderr.log");
    public async Task<string> TailAsync()
    {
        var logs = await ReadLogsAsync();
        return logs[^Math.Min(logs.Length, 8000)..];
    }
    private static async Task<string> ReadSharedAsync(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }
    public async ValueTask DisposeAsync()
    {
        if (!process.HasExited) { process.Kill(true); await process.WaitForExitAsync(); }
        await Task.WhenAll(stdoutTask, stderrTask);
        process.Dispose();
    }
}
