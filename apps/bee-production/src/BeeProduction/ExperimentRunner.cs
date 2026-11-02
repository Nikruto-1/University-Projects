using System.Diagnostics;
using System.Runtime.InteropServices;

namespace BeeProduction;

public static class ExperimentRunner
{
    private static bool warmed;
    public static string Runtime => RuntimeInformation.FrameworkDescription;

    public static void WarmUp()
    {
        if (warmed) return;
        _ = BeeOptimizer.Optimize(new Settings(Sources: 8, Iterations: 5, Limit: 2));
        warmed = true;
    }

    public static RunResult Run(Settings settings)
    {
        settings.Validate();
        WarmUp();
        // Only the synchronous optimizer (including initialization/history capture)
        // is timed. Warmup, analytic reference, formatting and file I/O are excluded.
        var timer = new Stopwatch();
        timer.Start();
        CoreResult core = BeeOptimizer.Optimize(settings);
        timer.Stop();
        Solution reference = ProfitModel.AnalyticMaximum(settings);
        double gap = Math.Max(0, reference.Profit - core.Best.Profit);
        double? relative = Math.Abs(reference.Profit) > 1e-12
            ? 100 * gap / Math.Abs(reference.Profit) : null;
        return new RunResult(ProfitModel.Formula, settings, core.Best, core.InitialBest,
            reference, gap, relative, core.Evaluations, core.ScoutVisits,
            core.LastImprovementCycle, timer.Elapsed.TotalMilliseconds, Runtime, core.History);
    }

    public static ExperimentResult Experiment(Settings basis, double[] caps, int[] cycles,
        int repeats, int seedStart)
    {
        if (caps.Length is < 1 or > 10 || cycles.Length is < 1 or > 12)
            throw new ArgumentException("Серія: 1–10 обсягів ресурсів і 1–12 значень кількості циклів.");
        if (caps.Distinct().Count() != caps.Length || cycles.Distinct().Count() != cycles.Length)
            throw new ArgumentException("Списки caps і cycles не повинні містити повторів.");
        if (repeats is < 1 or > 100 || (long)caps.Length * cycles.Length * repeats > 2000)
            throw new ArgumentException("repeats: 1–100; загалом не більше 2000 запусків.");
        if (seedStart < 0 || (long)seedStart + repeats - 1 > 1_000_000_000)
            throw new ArgumentException("Послідовність seed має лежати в межах 0–1000000000.");
        long work = 0;
        foreach (double cap in caps)
        foreach (int iterationCount in cycles)
        {
            (basis with { ResourceMax = cap, Iterations = iterationCount, Seed = seedStart }).Validate();
            work += (long)basis.Sources * iterationCount * repeats;
        }
        if (work > 20_000_000)
            throw new ArgumentException("Серія завелика: сума sources × iterations × repeats не може перевищувати 20000000.");
        WarmUp();
        var runs = new List<RunResult>();
        var summaries = new List<ExperimentSummary>();
        foreach (double cap in caps)
        foreach (int iterationCount in cycles)
        {
            var group = new RunResult[repeats];
            for (int repeat = 0; repeat < repeats; repeat++)
            {
                group[repeat] = Run(basis with { ResourceMax = cap,
                    Iterations = iterationCount, Seed = seedStart + repeat });
                runs.Add(group[repeat]);
            }
            double mean = group.Average(x => x.Best.Profit);
            double sd = repeats > 1 ? Math.Sqrt(group.Sum(x => Math.Pow(x.Best.Profit - mean, 2)) / (repeats - 1)) : 0;
            double? meanRelative = group.All(x => x.RelativeGapPct.HasValue)
                ? group.Average(x => x.RelativeGapPct!.Value) : null;
            summaries.Add(new ExperimentSummary(cap, iterationCount, repeats, mean, sd,
                group.Max(x => x.Best.Profit), group.Min(x => x.Best.Profit),
                group.Average(x => x.ElapsedMs), group.Average(x => x.AbsoluteGap),
                meanRelative, group.Average(x => (double)x.Evaluations), group.Average(x => (double)x.ScoutVisits)));
        }
        return new ExperimentResult(ProfitModel.Formula, Runtime, basis, caps, cycles,
            repeats, seedStart, runs.ToArray(), summaries.ToArray());
    }
}
