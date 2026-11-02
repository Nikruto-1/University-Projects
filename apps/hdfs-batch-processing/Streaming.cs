using System.Globalization;

namespace HdfsBatch;

public static class Streaming
{
    public static async Task MapperAsync(TextReader input, TextWriter output, string? inputFile = null, string? inputRoot = null)
    {
        inputFile ??= Environment.GetEnvironmentVariable("mapreduce_map_input_file")
            ?? Environment.GetEnvironmentVariable("map_input_file");
        inputRoot ??= Environment.GetEnvironmentVariable("HDFS_INPUT_ROOT");
        if (string.IsNullOrWhiteSpace(inputFile) || string.IsNullOrWhiteSpace(inputRoot))
            throw new InvalidOperationException("Mapper requires the framework input file and HDFS_INPUT_ROOT.");
        var key = RelativeInputKey(inputFile, inputRoot);
        while (await input.ReadLineAsync() is not null)
            await output.WriteLineAsync(key + "\t1");
    }

    public static string RelativeInputKey(string file, string root)
    {
        static string PathPart(string x) => Uri.TryCreate(x, UriKind.Absolute, out var u) && !string.IsNullOrEmpty(u.Scheme)
            ? Uri.UnescapeDataString(u.AbsolutePath) : x;
        var filePath = PathPart(file).Replace('\\', '/');
        var rootPath = PathPart(root).Replace('\\', '/').TrimEnd('/') + "/";
        if (!filePath.StartsWith(rootPath, StringComparison.Ordinal))
            throw new InvalidDataException("Input file is outside the job input directory.");
        var relative = filePath[rootPath.Length..];
        if (string.IsNullOrEmpty(relative) || relative.Contains('\t') || relative.Contains('\n') || relative.Contains('\r'))
            throw new InvalidDataException("Invalid mapper file key.");
        return relative;
    }

    public static async Task ReducerAsync(TextReader input, TextWriter output)
    {
        string? previous = null;
        long count = 0;
        while (await input.ReadLineAsync() is { } record)
        {
            var tab = record.LastIndexOf('\t');
            if (tab <= 0 || !long.TryParse(record.AsSpan(tab + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                throw new InvalidDataException("Reducer expects a file key and nonnegative integer separated by a tab.");
            var key = record[..tab];
            if (previous is not null && string.CompareOrdinal(previous, key) > 0)
                throw new InvalidDataException("Reducer input must be sorted by key.");
            if (previous is not null && previous != key)
            {
                await output.WriteLineAsync(previous + "\t" + count.ToString(CultureInfo.InvariantCulture));
                count = 0;
            }
            previous = key;
            count = checked(count + value);
        }
        if (previous is not null) await output.WriteLineAsync(previous + "\t" + count.ToString(CultureInfo.InvariantCulture));
    }
}
