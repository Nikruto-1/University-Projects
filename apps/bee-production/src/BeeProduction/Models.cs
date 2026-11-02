namespace BeeProduction;

public sealed record Settings(
    int Sources = 30, int Iterations = 100, int Limit = 30, int Seed = 9,
    double ResourceMax = 100, double HoursMax = 16, double FixedCost = 100)
{
    public void Validate()
    {
        if (Sources is < 2 or > 200) throw new ArgumentException("sources: ціле число від 2 до 200.");
        if (Iterations is < 1 or > 5000) throw new ArgumentException("iterations: ціле число від 1 до 5000.");
        if ((long)Sources * Iterations > 500_000) throw new ArgumentException("Добуток sources × iterations не може перевищувати 500000.");
        if (Limit is < 1 or > 100000) throw new ArgumentException("limit: ціле число від 1 до 100000.");
        if (Seed is < 0 or > 1_000_000_000) throw new ArgumentException("seed: ціле число від 0 до 1000000000.");
        if (!double.IsFinite(ResourceMax) || ResourceMax < 10 || ResourceMax > 10000) throw new ArgumentException("resource-max: скінченне число від 10 до 10000.");
        if (!double.IsFinite(HoursMax) || HoursMax < 1 || HoursMax > 1000) throw new ArgumentException("hours-max: скінченне число від 1 до 1000.");
        if (!double.IsFinite(FixedCost) || Math.Abs(FixedCost) > 1_000_000_000) throw new ArgumentException("fixed-cost: скінченне число від -1000000000 до 1000000000.");
    }
}

public sealed record Solution(double Resources, double Hours, double Profit);
public sealed record HistoryEntry(int Cycle, double BestProfit, double MeanProfit,
    double BestResources, double BestHours, int ScoutVisits, long Evaluations);
public sealed record CoreResult(Solution Best, Solution InitialBest, HistoryEntry[] History,
    long Evaluations, int ScoutVisits, int LastImprovementCycle);
public sealed record RunResult(string Model, Settings Settings, Solution Best, Solution InitialBest,
    Solution Reference, double AbsoluteGap, double? RelativeGapPct, long Evaluations,
    int ScoutVisits, int LastImprovementCycle, double ElapsedMs, string Runtime, HistoryEntry[] History);
public sealed record ExperimentSummary(double ResourceMax, int Iterations, int Repeats,
    double MeanProfit, double StdProfit, double BestProfit, double WorstProfit,
    double MeanElapsedMs, double MeanAbsoluteGap, double? MeanRelativeGapPct,
    double MeanEvaluations, double MeanScoutVisits);
public sealed record ExperimentResult(string Model, string Runtime, Settings BaseSettings,
    double[] ResourceCaps, int[] IterationCounts, int Repeats, int SeedStart,
    RunResult[] Runs, ExperimentSummary[] Summaries);
