using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace InterestNeighbors;

public sealed record AnalysisRequest(int UserId = 42, int RatingThreshold = 4, int MinCommon = 5, int K = 10, int Partitions = 4);
public sealed record Neighbor(int UserId, int Common, int Union, double Jaccard);
public sealed record InterestMetrics(int LikedRatings, int UsersWithLikes, int CandidatePairs, int EligiblePairs, int UsersWithNeighbors,
    int DirectedNeighbors, double Coverage, double MeanJaccard);
public sealed record EngineTiming(string Engine, double ElapsedMs, long? AllocatedBytes, long WorkingSetBefore, long WorkingSetAfter, int Partitions, int MaxWorkers, long AllocationCounterDeltaBytes);
public sealed record AnalysisResult(DatasetInfo Dataset, AnalysisRequest Parameters, InterestMetrics Metrics, EngineTiming[] Runs,
    bool ResultsEqual, string OutputSha256, int SelectedUserLikes, object[] Neighbors, string Csv, string Runtime, int LogicalProcessors);
public sealed record Computation(Dictionary<long, int> Common, Dictionary<int, Neighbor[]> Top, InterestMetrics Metrics, string Digest);
public sealed record LikesIndex(Rating[] Likes, Dictionary<int, HashSet<int>> ByUser);

public static class Analytics
{
    public static void Validate(AnalysisRequest p, MovieDataset data)
    {
        if (!data.Users.Contains(p.UserId)) throw new ArgumentException("Unknown user ID.");
        if (p.RatingThreshold is < 1 or > 5 || p.MinCommon is < 1 or > 1682 || p.K is < 1 or > 25 || p.Partitions is < 1 or > 16)
            throw new ArgumentException("Rating: 1..5; common films: 1..1682; K: 1..25; partitions: 1..16.");
    }

    public static LikesIndex Prepare(MovieDataset data, int threshold)
    {
        // Input is a set of liked movies per user: duplicate observations never increase intersection.
        var likes = data.Ratings.Where(x => x.Value >= threshold).DistinctBy(x => (x.UserId, x.MovieId)).ToArray();
        var byUser = data.Users.ToDictionary(id => id, _ => new HashSet<int>());
        foreach (var r in likes) byUser[r.UserId].Add(r.MovieId);
        return new(likes, byUser);
    }

    public static int Workers(int partitions) => Math.Max(1, Math.Min(partitions, Environment.ProcessorCount));
    public static long Key(int first, int second) => ((long)first << 32) | (uint)second;
    public static (int First, int Second) Decode(long key) => ((int)(key >> 32), (int)key);

    // Dense local counters avoid retaining millions of emitted pair objects.
    // Input IDs are verified 1..943; fixture IDs obey the same positive-ID convention.
    private static Dictionary<long, int> DecodeCounts(int[] counts, int width, int[] users)
    {
        var output = new Dictionary<long, int>();
        for (var a = 0; a < users.Length; a++)
            for (var b = a + 1; b < users.Length; b++)
            {
                var count = counts[users[a] * width + users[b]];
                if (count > 0) output[Key(users[a], users[b])] = count;
            }
        return output;
    }

    public static Dictionary<long, int> MapReduce(LikesIndex input, int partitions)
    {
        var ids = input.ByUser.Keys.Order().ToArray(); var width = ids.Max() + 1;
        var buckets = Enumerable.Range(0, partitions).Select(_ => new Dictionary<int, List<int>>()).ToArray();
        foreach (var r in input.Likes)
        {
            var bucket = buckets[r.MovieId % partitions];
            if (!bucket.TryGetValue(r.MovieId, out var users)) bucket[r.MovieId] = users = [];
            users.Add(r.UserId);
        }
        var partial = new int[partitions][];
        Parallel.For(0, partitions, new ParallelOptions { MaxDegreeOfParallelism = Workers(partitions) }, index =>
        {
            var counts = new int[width * width];
            foreach (var users in buckets[index].Values)
            {
                users.Sort();
                for (var a = 0; a < users.Count; a++)
                    for (var b = a + 1; b < users.Count; b++)
                        counts[users[a] * width + users[b]]++;
            }
            partial[index] = counts;
        });
        var reduced = new int[width * width];
        foreach (var local in partial)
            for (var index = 0; index < local.Length; index++) reduced[index] += local[index];
        return DecodeCounts(reduced, width, ids);
    }

    public static Dictionary<long, int> PlinqSelfJoin(LikesIndex input, int partitions)
    {
        var ids = input.ByUser.Keys.Order().ToArray(); var width = ids.Max() + 1;
        var buckets = Enumerable.Range(0, partitions).Select(_ => new List<Rating>()).ToArray();
        foreach (var rating in input.Likes) buckets[rating.MovieId % partitions].Add(rating);
        var partial = buckets.AsParallel().WithDegreeOfParallelism(Workers(partitions))
            .Select(bucket =>
            {
                var counts = new int[width * width];
                var pairs = bucket.Join(bucket, left => left.MovieId, right => right.MovieId,
                        (left, right) => (First: left.UserId, Second: right.UserId))
                    .Where(pair => pair.First < pair.Second);
                // Streaming aggregation: do not materialize every joined pair in GroupBy lists.
                foreach (var pair in pairs) counts[pair.First * width + pair.Second]++;
                return counts;
            }).ToArray();
        var result = new int[width * width];
        for (var index = 0; index < result.Length; index++)
            result[index] = partial.Sum(part => part[index]);
        return DecodeCounts(result, width, ids);
    }

    public static Computation Finish(LikesIndex input, Dictionary<long, int> common, AnalysisRequest p)
    {
        var neighbors = input.ByUser.Keys.ToDictionary(id => id, _ => new List<Neighbor>());
        var eligible = 0;
        foreach (var (key, count) in common)
        {
            if (count < p.MinCommon) continue;
            var (first, second) = Decode(key);
            var union = input.ByUser[first].Count + input.ByUser[second].Count - count;
            if (count <= 0 || union < count) throw new InvalidDataException("Invalid set intersection.");
            var score = (double)count / union;
            neighbors[first].Add(new(second, count, union, score));
            neighbors[second].Add(new(first, count, union, score));
            eligible++;
        }
        var top = neighbors.ToDictionary(x => x.Key, x => x.Value.OrderByDescending(n => n.Jaccard)
            .ThenByDescending(n => n.Common).ThenBy(n => n.UserId).Take(p.K).ToArray());
        var selected = top.Values.SelectMany(x => x).ToArray();
        var covered = top.Count(x => x.Value.Length > 0);
        var metrics = new InterestMetrics(input.Likes.Length, input.ByUser.Count(x => x.Value.Count > 0), common.Count, eligible,
            covered, selected.Length, (double)covered / top.Count, selected.Length == 0 ? 0 : selected.Average(x => x.Jaccard));
        // Digest covers all pair intersections and complete ordered top-K, not just the selected screen user.
        var canonical = new StringBuilder();
        foreach (var pair in common.OrderBy(x => x.Key)) canonical.Append(pair.Key).Append(':').Append(pair.Value).Append(';');
        foreach (var user in top.OrderBy(x => x.Key))
            foreach (var n in user.Value) canonical.Append(user.Key).Append('>').Append(n.UserId).Append(':').Append(n.Common).Append('/').Append(n.Union).Append(';');
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString())));
        return new(common, top, metrics, digest);
    }

    public static (Computation Output, EngineTiming Timing) Measure(LikesIndex input, AnalysisRequest p, string engine)
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh(); var beforeWorking = process.WorkingSet64;
        var allocated = GC.GetTotalAllocatedBytes(true);
        var clock = Stopwatch.StartNew();
        var common = engine switch { "mapreduce" => MapReduce(input, p.Partitions), "plinq" => PlinqSelfJoin(input, p.Partitions), _ => throw new ArgumentException("Unknown engine.") };
        var output = Finish(input, common, p);
        clock.Stop();
        var delta = GC.GetTotalAllocatedBytes(true) - allocated;
        // A decreasing runtime counter is an invalid measurement, not negative consumption.
        long? bytes = delta >= 0 ? delta : null;
        process.Refresh();
        return (output, new(engine, clock.Elapsed.TotalMilliseconds, bytes, beforeWorking, process.WorkingSet64, p.Partitions, Workers(p.Partitions), delta));
    }

    public static bool Equal(Computation first, Computation second) => first.Digest == second.Digest &&
        first.Common.Count == second.Common.Count && first.Common.All(x => second.Common.GetValueOrDefault(x.Key) == x.Value);

    public static AnalysisResult Analyze(MovieDataset data, AnalysisRequest p)
    {
        Validate(p, data);
        var input = Prepare(data, p.RatingThreshold);
        var first = Measure(input, p, "mapreduce");
        var second = Measure(input, p, "plinq");
        if (!Equal(first.Output, second.Output)) throw new InvalidDataException("The two independent algorithms disagree.");
        var selected = first.Output.Top[p.UserId].Select(n => (object)new
        {
            userId = n.UserId, n.Common, n.Union, n.Jaccard, likedMovies = input.ByUser[n.UserId].Count,
            sharedMovies = input.ByUser[p.UserId].Intersect(input.ByUser[n.UserId]).Order()
                .Take(12).Select(id => data.Movies[id]).ToArray()
        }).ToArray();
        var csv = new StringBuilder("user_id,neighbor_id,common_movies,union_movies,jaccard\n");
        foreach (var user in first.Output.Top.OrderBy(x => x.Key))
            foreach (var n in user.Value) csv.Append(CultureInfo.InvariantCulture, $"{user.Key},{n.UserId},{n.Common},{n.Union},{n.Jaccard:R}\n");
        return new(data.Info, p, first.Output.Metrics, [first.Timing, second.Timing], true, first.Output.Digest,
            input.ByUser[p.UserId].Count, selected, csv.ToString(), RuntimeInformation.FrameworkDescription, Environment.ProcessorCount);
    }

    public static double ListStability(Dictionary<int, Neighbor[]> current, Dictionary<int, Neighbor[]> baseline)
    {
        var values = new List<double>();
        foreach (var user in baseline.Keys)
        {
            var a = current[user].Select(x => x.UserId).ToHashSet(); var b = baseline[user].Select(x => x.UserId).ToHashSet();
            var union = a.Union(b).Count();
            if (union > 0) values.Add((double)a.Intersect(b).Count() / union);
        }
        return values.Count == 0 ? 1 : values.Average();
    }
}
