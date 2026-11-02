using System.Text.Json.Serialization;

namespace PavilionPlanner;

public sealed record PavilionPoint(
    [property: JsonRequired] int Id,
    [property: JsonRequired] string Name,
    [property: JsonRequired] double X,
    [property: JsonRequired] double Y);
public sealed record PavilionBounds(double Width, double Height, string Unit);

public sealed record RunRequest
{
    public string Algorithm { get; init; } = "as";
    public int Ants { get; init; } = 30;
    public int Iterations { get; init; } = 60;
    public double Alpha { get; init; } = 1;
    public double Beta { get; init; } = 3;
    public double Rho { get; init; } = .35;
    public double Q { get; init; } = 100;
    public double TauMin { get; init; } = .001;
    public double TauMax { get; init; } = 5;
    public int Seed { get; init; } = 9;
    public int Repeats { get; init; } = 10;
    public bool ReturnToStart { get; init; } = true;
    public PavilionPoint[]? Points { get; init; }
}

public sealed record AlgorithmSettings(int Ants, int Iterations, double Alpha, double Beta,
    double Rho, double Q, double TauMin, double TauMax, bool ReturnToStart);

public sealed record ReferenceResult(double NearestNeighborLength, double? ExactLength, int[]? ExactRoute);

public sealed record RunResult(string Algorithm, int Seed, int[] Route, double BestLength,
    double InitialLength, double[] History, long Evaluations, int LastImprovementIteration,
    double ElapsedMs, long AllocatedBytes, long WorkingArrayBytes, PavilionPoint[] Points,
    double[][] Pheromone, double PheromoneMin, double PheromoneMax, ReferenceResult Reference,
    double? GapPct, AlgorithmSettings Settings, string Source = "csharp");

public sealed record AlgorithmComparison(string Algorithm, double MeanLength, double StdLength,
    double BestLength, double WorstLength, double MeanElapsedMs, double MeanAllocatedBytes,
    double MeanWorkingArrayBytes, double MeanLastImprovementIteration, double? MeanGapPct,
    double MeanEvaluations, double[] Lengths, RunResult[] Runs, double[] MeanHistory);

public sealed record ComparisonResult(AlgorithmSettings Settings, PavilionPoint[] Points, int Repeats,
    AlgorithmComparison[] Algorithms, ReferenceResult Reference, string Source = "csharp");
