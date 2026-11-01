using System.Net;
using System.Text.Json;

namespace HdfsBatch;

public sealed class HdfsClient : IDisposable
{
    private readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(45) };
    private readonly Uri endpoint;
    private readonly HashSet<int> allowedPorts;
    public HdfsClient(int nameNodeHttpPort, int dataNodeHttpPort)
    {
        endpoint = new Uri($"http://127.0.0.1:{nameNodeHttpPort}");
        allowedPorts = [nameNodeHttpPort, dataNodeHttpPort];
    }

    private Uri Url(string path, string operation) => new(endpoint,
        "/webhdfs/v1/" + string.Join('/', path.TrimStart('/').Split('/').Select(Uri.EscapeDataString)) + "?user.name=student&op=" + operation);

    private Uri LocalRedirect(string location)
    {
        if (!Uri.TryCreate(location, UriKind.Absolute, out var uri) || uri.Scheme != "http" ||
            !IPAddress.TryParse(uri.Host, out var address) || !IPAddress.IsLoopback(address) ||
            !allowedPorts.Contains(uri.Port) || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment) ||
            !uri.AbsolutePath.StartsWith("/webhdfs/v1/", StringComparison.Ordinal))
            throw new InvalidDataException("WebHDFS returned a redirect outside the private local cluster.");
        return uri;
    }

    public async Task MkdirsAsync(string path, CancellationToken token = default)
    {
        using var response = await http.PutAsync(Url(path, "MKDIRS"), null, token);
        await EnsureAsync(response, token);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
        if (!doc.RootElement.GetProperty("boolean").GetBoolean()) throw new IOException("HDFS MKDIRS returned false.");
    }

    public async Task CreateAsync(string path, byte[] bytes, CancellationToken token = default)
    {
        // The first CREATE request asks the NameNode for a JSON redirect and sends no file body.
        using var first = await http.PutAsync(Url(path, "CREATE&overwrite=false&replication=1&blocksize=1048576&noredirect=true"), null, token);
        await EnsureAsync(first, token);
        using var doc = JsonDocument.Parse(await first.Content.ReadAsByteArrayAsync(token));
        var location = doc.RootElement.GetProperty("Location").GetString() ?? throw new IOException("Missing CREATE location.");
        using var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new("application/octet-stream");
        using var second = await http.PutAsync(LocalRedirect(location), content, token);
        await EnsureAsync(second, token);
    }

    public async Task<byte[]> OpenAsync(string path, CancellationToken token = default)
    {
        using var first = await http.GetAsync(Url(path, "OPEN&noredirect=true"), token);
        await EnsureAsync(first, token);
        using var doc = JsonDocument.Parse(await first.Content.ReadAsByteArrayAsync(token));
        var location = doc.RootElement.GetProperty("Location").GetString() ?? throw new IOException("Missing OPEN location.");
        using var second = await http.GetAsync(LocalRedirect(location), token);
        await EnsureAsync(second, token);
        return await second.Content.ReadAsByteArrayAsync(token);
    }

    public async Task<HdfsStatus[]> ListAsync(string path, CancellationToken token = default)
    {
        using var response = await http.GetAsync(Url(path, "LISTSTATUS"), token);
        await EnsureAsync(response, token);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
        return doc.RootElement.GetProperty("FileStatuses").GetProperty("FileStatus").EnumerateArray()
            .Select(x => ParseStatus(path, x)).ToArray();
    }

    public async Task<HdfsStatus> StatusAsync(string path, CancellationToken token = default)
    {
        using var response = await http.GetAsync(Url(path, "GETFILESTATUS"), token);
        await EnsureAsync(response, token);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
        var status = ParseStatus(Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "/", doc.RootElement.GetProperty("FileStatus"));
        return status with { Name = path.Split('/').Last(), Path = path };
    }

    private static HdfsStatus ParseStatus(string parent, JsonElement item)
    {
        var name = item.GetProperty("pathSuffix").GetString() ?? "";
        return new(name, parent.TrimEnd('/') + "/" + name, item.GetProperty("type").GetString()!,
            item.GetProperty("length").GetInt64(), item.GetProperty("replication").GetInt32());
    }

    private static async Task EnsureAsync(HttpResponseMessage response, CancellationToken token)
    {
        if (!response.IsSuccessStatusCode)
            throw new IOException($"WebHDFS HTTP {(int)response.StatusCode}: {System.Text.Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync(token))}");
    }

    public void Dispose() => http.Dispose();
}

public sealed record HdfsStatus(string Name, string Path, string Type, long Bytes, int Replication);
