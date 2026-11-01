using System.Runtime.InteropServices;

namespace InterestNeighbors;

public sealed record SensitivityRow(int RatingThreshold, int MinCommon, InterestMetrics Metrics, double ListJaccardVsBaseline, bool EnginesEqual, string OutputSha256);
public sealed record PartitionRow(int Partitions, int MaxWorkers, string Engine, int Repeats, double MedianMs, double MinMs, double MaxMs,
    long? MedianAllocatedBytes, EngineTiming[] Samples, bool SameResult);
public sealed record ExperimentResult(DatasetInfo Dataset, object Baseline, SensitivityRow[] Sensitivity, PartitionRow[] PartitionTiming,
    string Runtime, string OperatingSystem, int LogicalProcessors, string TimingScope, string MemoryScope, string QualityScope, DateTime ExecutedAtUtc);

public static class Experiments
{
    private static double Median(IEnumerable<double> values)
    {
        var a = values.Order().ToArray();
        return a.Length % 2 == 1 ? a[a.Length / 2] : (a[a.Length / 2 - 1] + a[a.Length / 2]) / 2;
    }

    public static ExperimentResult Run(MovieDataset data, int repeats = 3, CancellationToken token = default, int? onlyRating = null, int? onlyPartition = null)
    {
        if (repeats is < 1 or > 3) throw new ArgumentException("Repeats: 1..3.");
        if (onlyRating.HasValue && !new[] { 3, 4, 5 }.Contains(onlyRating.Value) || onlyPartition.HasValue && !new[] { 1, 2, 4, 8 }.Contains(onlyPartition.Value)) throw new ArgumentException("Invalid experiment chunk.");
        if (onlyRating.HasValue && onlyPartition.HasValue) throw new ArgumentException("Choose one chunk type.");
        var baseline = new AnalysisRequest();
        var baselineLikes = Analytics.Prepare(data, baseline.RatingThreshold);
        var baselineResult = Analytics.Finish(baselineLikes, Analytics.MapReduce(baselineLikes, baseline.Partitions), baseline);
        var sensitivity = new List<SensitivityRow>();
        foreach (var rating in onlyPartition.HasValue ? Array.Empty<int>() : onlyRating.HasValue ? [onlyRating.Value] : new[] { 3, 4, 5 })
        {
            var likes = Analytics.Prepare(data, rating);
            // Compute intersections once per rating threshold. The common-count filter is applied afterwards.
            var explicitPairs = Analytics.MapReduce(likes, 4);
            var queryPairs = Analytics.PlinqSelfJoin(likes, 4);
            foreach (var minCommon in new[] { 1, 5, 10 })
            {
                token.ThrowIfCancellationRequested();
                var parameters = baseline with { RatingThreshold = rating, MinCommon = minCommon };
                var a = Analytics.Finish(likes, explicitPairs, parameters);
                var b = Analytics.Finish(likes, queryPairs, parameters);
                if (!Analytics.Equal(a, b)) throw new InvalidDataException("Sensitivity engine mismatch.");
                sensitivity.Add(new(rating, minCommon, a.Metrics, Analytics.ListStability(a.Top, baselineResult.Top), true, a.Digest));
            }
        }
        var timing = new List<PartitionRow>();
        foreach (var partitions in onlyRating.HasValue ? Array.Empty<int>() : onlyPartition.HasValue ? [onlyPartition.Value] : new[] { 1, 2, 4, 8 })
        {
            var p = baseline with { Partitions = partitions };
            var samples = new Dictionary<string, List<EngineTiming>> { ["mapreduce"] = [], ["plinq"] = [] };
            foreach (var engine in samples.Keys) Analytics.Measure(baselineLikes, p, engine); // excluded warmup
            for (var repetition = 0; repetition < repeats; repetition++)
            {
                var order = repetition % 2 == 0 ? new[] { "mapreduce", "plinq" } : new[] { "plinq", "mapreduce" };
                foreach (var engine in order)
                {
                    token.ThrowIfCancellationRequested();
                    // Collection is outside the measured interval; the process is dedicated to this experiment.
                    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    var run = Analytics.Measure(baselineLikes, p, engine);
                    if (run.Output.Digest != baselineResult.Digest) throw new InvalidDataException("Partition count changed the result.");
                    samples[engine].Add(run.Timing);
                }
            }
            foreach (var (engine, runs) in samples)
                timing.Add(new(partitions, Analytics.Workers(partitions), engine, repeats, Median(runs.Select(x => x.ElapsedMs)),
                    runs.Min(x => x.ElapsedMs), runs.Max(x => x.ElapsedMs), runs.All(x => x.AllocatedBytes.HasValue) ? (long?)Median(runs.Select(x => (double)x.AllocatedBytes!.Value)) : null, runs.ToArray(), true));
        }
        return new(data.Info, new { baseline.RatingThreshold, baseline.MinCommon, baseline.K, baseline.Partitions }, sensitivity.ToArray(), timing.ToArray(),
            RuntimeInformation.FrameworkDescription, RuntimeInformation.OSDescription, Environment.ProcessorCount,
            "In-memory pair computation, Jaccard, ordered top-K and digest. Excludes dataset I/O, parsing, rating filtering, warmup, GC before a sample, HTTP and CSV serialization.",
            "AllocatedBytes is a process-wide managed-allocation delta, not peak RAM. If a runtime counter decreases, AllocatedBytes and the corresponding median are null; the signed raw delta remains in AllocationCounterDeltaBytes. WorkingSetBefore/After are OS process snapshots, not per-engine peak memory. Unrelated concurrent allocations can affect HTTP measurements.",
            "Coverage, mean selected-edge Jaccard and mean neighbor-list Jaccard against rating>=4/common>=5/K=10. Users with two empty neighbor lists are excluded from list Jaccard. These are structural/stability metrics, not predictive accuracy or a held-out relevance evaluation.", DateTime.UtcNow);
    }
}
