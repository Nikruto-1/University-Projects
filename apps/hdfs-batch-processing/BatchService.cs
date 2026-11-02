using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace HdfsBatch;

public sealed record InputFile(string? Name, string? Content);
public sealed record RunRequest(InputFile[]? Files);
public sealed record ProcessedFile(string Name, string HdfsPath, long Bytes, string Sha256, long LineCount);
public sealed record OutputFile(string Name, long Bytes, string Content);
public sealed record NameNodeAddress(string Host, int Port);
public sealed record RunResult(string RunId, string Mode, string HdfsUri, NameNodeAddress Namenode,
    int DataNodeCount, int Replication, string InputPath, string OutputPath, ProcessedFile[] Files,
    long TotalLines, JobRun Job, OutputFile[] OutputFiles, HdfsStatus[] Directory, long DurationMs);
public sealed class BatchValidationException(string message) : Exception(message);
public sealed class BatchBusyException() : Exception("A Hadoop Streaming job is already running. Try again after it finishes.");

public sealed record JobRun(string Id, string State, string Framework, long? MapInputRecords,
    long? ReduceInputGroups, long? ReduceOutputRecords, long? BytesRead, long? BytesWritten)
{
    public static JobRun FromLog(string log)
    {
        var ids = Regex.Matches(log, @"\bjob_local\d+_\d+\b");
        if (ids.Count == 0) throw new InvalidDataException("The successful Hadoop job did not report an actual job ID.");
        long? Counter(string name)
        {
            var matches = Regex.Matches(log, @"(?m)^\s*" + Regex.Escape(name) + @"=([0-9,]+)\s*$");
            return matches.Count == 0 ? null : long.Parse(matches[^1].Groups[1].Value.Replace(",", ""), CultureInfo.InvariantCulture);
        }
        return new(ids[^1].Value, "SUCCEEDED", "local", Counter("Map input records"),
            Counter("Reduce input groups"), Counter("Reduce output records"),
            Counter("HDFS: Number of bytes read"), Counter("HDFS: Number of bytes written"));
    }
}

public sealed class BatchService(HadoopRuntime runtime)
{
    public const int MaxFiles = 12;
    public const int MaxFileBytes = 65536;
    private readonly SemaphoreSlim jobGate = new(1, 1);
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static (string Name, byte[] Bytes)[] Validate(RunRequest? request)
    {
        if (request?.Files is null || request.Files.Length is < 1 or > MaxFiles)
            throw new BatchValidationException("Supply between 1 and 12 text files.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return request.Files.Select(file =>
        {
            if (file?.Name is null || !Regex.IsMatch(file.Name, @"\A[A-Za-z0-9_-]{1,64}\.txt\z"))
                throw new BatchValidationException("File names must match [A-Za-z0-9_-]{1,64}.txt.");
            if (!seen.Add(file.Name)) throw new BatchValidationException("Duplicate file names are not allowed.");
            if (file.Content is null) throw new BatchValidationException("File content cannot be null.");
            byte[] bytes;
            try { bytes = Utf8.GetBytes(file.Content); }
            catch (EncoderFallbackException) { throw new BatchValidationException("File content contains an unpaired UTF-16 surrogate."); }
            if (bytes.Length > MaxFileBytes) throw new BatchValidationException("Each file must contain at most 65536 UTF-8 bytes.");
            return (file.Name, bytes);
        }).ToArray();
    }

    public async Task<RunResult> RunAsync(RunRequest request, CancellationToken token = default)
    {
        var inputs = Validate(request);
        if (!await jobGate.WaitAsync(0, token)) throw new BatchBusyException();
        try
        {
            var timer = Stopwatch.StartNew();
            var id = DateTime.UtcNow.ToString("yyyyMMddTHHmmss", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N")[..10];
            var root = "/runs/" + id;
            var inputPath = root + "/input";
            var outputPath = root + "/output";
            await runtime.Hdfs.MkdirsAsync(inputPath, token);
            foreach (var file in inputs) await runtime.Hdfs.CreateAsync(inputPath + "/" + file.Name, file.Bytes, token);
            var job = await runtime.RunStreamingAsync(inputPath, outputPath, token);
            var initialOutput = await runtime.Hdfs.ListAsync(outputPath, token);
            var counts = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var file in initialOutput.Where(x => x.Type == "FILE" && x.Name.StartsWith("part-", StringComparison.Ordinal)))
            {
                var content = Utf8.GetString(await runtime.Hdfs.OpenAsync(file.Path, token));
                using var reader = new StringReader(content);
                while (reader.ReadLine() is { } line)
                {
                    var parts = line.Split('\t');
                    if (parts.Length != 2 || !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
                        !inputs.Any(x => x.Name == parts[0]) || !counts.TryAdd(parts[0], count))
                        throw new InvalidDataException("Unexpected reducer output read from HDFS.");
                }
            }
            var results = new List<ProcessedFile>();
            foreach (var file in inputs)
            {
                var path = inputPath + "/" + file.Name;
                var metadata = await runtime.Hdfs.StatusAsync(path, token);
                if (metadata.Bytes != file.Bytes.LongLength || metadata.Replication != 1) throw new IOException("HDFS source metadata mismatch.");
                var storedBytes = await runtime.Hdfs.OpenAsync(path, token);
                if (!storedBytes.AsSpan().SequenceEqual(file.Bytes)) throw new IOException("HDFS source readback differs from uploaded bytes.");
                // Empty files produce no mapper records. Their zero is derived from actual HDFS metadata.
                if (!counts.TryGetValue(file.Name, out var count))
                {
                    if (metadata.Bytes != 0) throw new InvalidDataException("Reducer omitted a nonempty input file.");
                    count = 0;
                }
                results.Add(new(file.Name, path, metadata.Bytes, Convert.ToHexString(SHA256.HashData(storedBytes)).ToLowerInvariant(), count));
            }
            var summary = string.Join("\n", results.OrderBy(x => x.Name, StringComparer.Ordinal)
                .Select(x => x.Name + "\t" + x.LineCount.ToString(CultureInfo.InvariantCulture))) + "\n";
            await runtime.Hdfs.CreateAsync(outputPath + "/result.tsv", Utf8.GetBytes(summary), token);
            var outputStatuses = await runtime.Hdfs.ListAsync(outputPath, token);
            var outputFiles = new List<OutputFile>();
            foreach (var file in outputStatuses.Where(x => x.Type == "FILE").OrderBy(x => x.Name, StringComparer.Ordinal))
                outputFiles.Add(new(file.Name, file.Bytes, Utf8.GetString(await runtime.Hdfs.OpenAsync(file.Path, token))));
            var directory = new List<HdfsStatus>();
            await ListTreeAsync(root, directory, token);
            long total = 0;
            foreach (var item in results) total = checked(total + item.LineCount);
            return new(id, Program.Mode, runtime.HdfsUri, new("127.0.0.1", runtime.RpcPort), 1, 1,
                inputPath, outputPath, results.ToArray(), total, job, outputFiles.ToArray(), directory.ToArray(), timer.ElapsedMilliseconds);
        }
        finally { jobGate.Release(); }
    }

    private async Task ListTreeAsync(string path, List<HdfsStatus> result, CancellationToken token)
    {
        foreach (var status in (await runtime.Hdfs.ListAsync(path, token)).OrderBy(x => x.Name, StringComparer.Ordinal))
        {
            result.Add(status);
            if (status.Type == "DIRECTORY") await ListTreeAsync(status.Path, result, token);
        }
    }
}
