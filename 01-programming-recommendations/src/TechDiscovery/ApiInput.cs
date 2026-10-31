using System.Text.Json;
using System.Text.Json.Serialization;

namespace TechDiscovery;

public static class ApiInput
{
    public const int MaxBodyBytes = 32_768;
    private static readonly JsonSerializerOptions InputOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 16
    };

    public static async Task<T> Read<T>(HttpRequest request) where T : class
    {
        if (request.ContentType is null || !request.ContentType.Split(';')[0].Trim().Equals("application/json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Content-Type must be application/json.");
        if (request.ContentLength > MaxBodyBytes) throw new ArgumentException("Request body exceeds 32768 bytes.");
        using var body = new MemoryStream();
        var buffer = new byte[4096];
        int read;
        while ((read = await request.Body.ReadAsync(buffer)) > 0)
        {
            if (body.Length + read > MaxBodyBytes) throw new ArgumentException("Request body exceeds 32768 bytes.");
            body.Write(buffer, 0, read);
        }
        using var json = JsonDocument.Parse(body.ToArray(), new JsonDocumentOptions { MaxDepth = 16 });
        if (json.RootElement.ValueKind != JsonValueKind.Object) throw new ArgumentException("Request must be a JSON object.");
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in json.RootElement.EnumerateObject())
            if (!names.Add(property.Name)) throw new ArgumentException("Duplicate JSON properties are not allowed.");
        return json.RootElement.Deserialize<T>(InputOptions)
            ?? throw new ArgumentException("Request must not be null.");
    }
}
