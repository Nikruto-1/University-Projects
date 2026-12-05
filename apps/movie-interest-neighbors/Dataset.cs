using System.Globalization;
using System.IO.Compression;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography;
using System.Text;

namespace InterestNeighbors;

public readonly record struct Rating(int UserId, int MovieId, int Value);
public sealed record Movie(int Id, string Title);
public sealed record DatasetInfo(string Name, int Ratings, int Users, int Movies, string ArchiveSha256, string RatingsSha256, string Source);

public sealed class MovieDataset(Rating[] ratings, int[] users, Dictionary<int, Movie> movies, DatasetInfo info)
{
    public Rating[] Ratings { get; } = ratings;
    public int[] Users { get; } = users;
    public Dictionary<int, Movie> Movies { get; } = movies;
    public DatasetInfo Info { get; } = info;
    public const string DownloadUrl = "https://files.grouplens.org/datasets/movielens/ml-100k.zip";
    public const string ArchiveHash = "50d2a982c66986937beb9ffb3aa76efe955bf3d5c6b761f4e3a7cd717c6a3229";

    public static async Task PrepareAsync(string folder, string? archive = null)
    {
        byte[] bytes;
        if (archive is not null) bytes = await File.ReadAllBytesAsync(archive);
        else
        {
            // GroupLens is transitioning away from the distrusted emSign root.
            // Accept the exact legacy leaf only for this checksum-pinned public archive.
            const string legacyLeaf = "405F9555496E4EDB08C9C44556BAE57B51739A113E9C29CEAC86713F08511ECB";
            using var handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
                    errors == SslPolicyErrors.None ||
                    (request.RequestUri == new Uri(DownloadUrl) &&
                     errors == SslPolicyErrors.RemoteCertificateChainErrors &&
                     chain?.ChainStatus is [{ Status: X509ChainStatusFlags.UntrustedRoot }] &&
                     certificate?.GetCertHashString(HashAlgorithmName.SHA256) == legacyLeaf)
            };
            using var http = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30),
                MaxResponseContentBufferSize = 5_000_000
            };
            bytes = await http.GetByteArrayAsync(DownloadUrl);
        }
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != ArchiveHash)
            throw new InvalidDataException("Official MovieLens 100K archive checksum differs.");
        Directory.CreateDirectory(folder);
        using var zip = new ZipArchive(new MemoryStream(bytes));
        foreach (var name in new[] { "u.data", "u.item", "u.user", "README" })
        {
            var entry = zip.GetEntry("ml-100k/" + name) ?? throw new InvalidDataException("Missing dataset entry: " + name);
            await using var input = entry.Open();
            using var output = new MemoryStream();
            await input.CopyToAsync(output);
            var target = Path.Combine(folder, name);
            var content = output.ToArray();
            if (File.Exists(target))
            {
                if (!(await File.ReadAllBytesAsync(target)).AsSpan().SequenceEqual(content))
                    throw new IOException("Existing dataset file differs; choose a separate data directory: " + target);
            }
            else await File.WriteAllBytesAsync(target, content);
        }
    }

    public static MovieDataset Load(string folder)
    {
        var expected = new Dictionary<string, string>
        {
            ["u.data"] = "06416e597f82b7342361e41163890c81036900f418ad91315590814211dca490",
            ["u.item"] = "553841ebc7de3a0fd0d6b62a204ea30c1e651aacfb2814c7a6584ac52f2c5701",
            ["u.user"] = "f120e114da2e8cf314fd28f99417c94ae9ddf1cb6db8ce0e4b5995d40e90e62c"
        };
        foreach (var (file, expectedHash) in expected)
            if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, file)))) != expectedHash)
                throw new InvalidDataException("Dataset file checksum differs: " + file);
        var userIds = File.ReadLines(Path.Combine(folder, "u.user"))
            .Select(line => int.Parse(line.Split('|')[0], CultureInfo.InvariantCulture)).Order().ToArray();
        if (userIds.Length != 943 || userIds.Distinct().Count() != 943 || userIds.First() != 1 || userIds.Last() != 943)
            throw new InvalidDataException("Expected 943 distinct MovieLens 100K user IDs.");
        var movies = File.ReadLines(Path.Combine(folder, "u.item"), Encoding.Latin1)
            .Select(line => line.Split('|')).Select(x => new Movie(int.Parse(x[0], CultureInfo.InvariantCulture), x[1]))
            .ToDictionary(x => x.Id);
        if (movies.Count != 1682) throw new InvalidDataException("Expected 1682 movies.");
        var seen = new HashSet<long>();
        var userSet = userIds.ToHashSet();
        var ratings = File.ReadLines(Path.Combine(folder, "u.data")).Select(line =>
        {
            var fields = line.Split('\t');
            if (fields.Length != 4) throw new InvalidDataException("Expected four rating fields.");
            var values = fields.Select(x => long.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            var item = new Rating(checked((int)values[0]), checked((int)values[1]), checked((int)values[2]));
            if (!userSet.Contains(item.UserId) || !movies.ContainsKey(item.MovieId) || item.Value is < 1 or > 5 || values[3] < 0)
                throw new InvalidDataException("Invalid rating or missing metadata.");
            if (!seen.Add(((long)item.UserId << 32) | (uint)item.MovieId))
                throw new InvalidDataException("Duplicate user/movie rating.");
            return item;
        }).ToArray();
        if (ratings.Length != 100000) throw new InvalidDataException("Expected all 100000 original ratings.");
        var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, "u.data"))));
        return new(ratings, userIds, movies, new("MovieLens 100K", ratings.Length, userIds.Length, movies.Count, ArchiveHash, hash,
            "https://grouplens.org/datasets/movielens/100k/"));
    }
}
