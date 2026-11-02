namespace GeneticArena;

public sealed record RunRequest
{
    public string? Algorithm { get; init; } = "coevolution";
    public int PopulationSize { get; init; } = 40;
    public int Generations { get; init; } = 40;
    public double MutationRate { get; init; } = .12;
    public double CrossoverRate { get; init; } = .85;
    public int Seed { get; init; } = 9;
    public int Repeats { get; init; } = 3;
    public int[][]? PayoffMatrix { get; init; }
}

public sealed record Segment(int FromTurn, string Template);
public sealed record Scenario(string Id, string NameUk, string NameEn, int Turns, int InitialState, string Opponent, Segment[] Segments);
public sealed record GenerationPoint(int Generation, double BestFitness, double Diversity);
public sealed record MatchTurn(int Turn, int State, int Action, int OpponentAction, int Reward, int CumulativeReward, string OpponentTemplate);
public sealed record ScenarioResult(string Id, string NameUk, string NameEn, int Turns, string Opponent, double WinRatePct, int Wins, int Draws, int Losses, double MeanPayoff, double Roughness, double[] MeanRewardByTurn, MatchTurn[] SampleMatch);
public sealed record RunResult(string Algorithm, int Seed, double ElapsedMs, int[] BestStrategy, double TrainingFitness, double WinRatePct, int Wins, int Draws, int Losses, int WinningStrategies, int TotalStrategies, long Evaluations, long SimulatedTurns, long TrainingEvaluations, long ValidationEvaluations, long MatchEvaluations, GenerationPoint[] History, ScenarioResult[] ScenarioResults);
public sealed record AlgorithmSummary(string Algorithm, double MeanWinRatePct, double StdWinRatePct, double MeanElapsedMs, double MeanWinningStrategies, double MeanEvaluations, double MeanSimulatedTurns, RunResult[] Runs);
public sealed record ComparisonResult(object Settings, int Repeats, AlgorithmSummary[] Algorithms);
