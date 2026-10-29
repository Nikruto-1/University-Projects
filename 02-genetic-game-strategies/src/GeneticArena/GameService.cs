using System.Diagnostics;

namespace GeneticArena;

public static class GameService
{
    public const int ValidationMatchesPerScenario = 10;
    public static readonly Scenario[] Scenarios =
    [
        new("aggressive-50", "Агресивний суперник · 50 ходів", "Aggressive opponent · 50 turns", 50, 0, "aggressive", [new(1, "aggressive")]),
        new("defensive-50", "Оборонний суперник · 50 ходів", "Defensive opponent · 50 turns", 50, 1, "defensive", [new(1, "defensive")]),
        new("random-50", "Випадковий суперник · 50 ходів", "Random opponent · 50 turns", 50, 2, "random", [new(1, "random")]),
        new("switch-100", "Зміна атаки на оборону · 100 ходів", "Attack to defence switch · 100 turns", 100, 3, "switch", [new(1, "aggressive"), new(51, "defensive")]),
        new("mixed-100", "Три типи суперника · 100 ходів", "Three opponent types · 100 turns", 100, 4, "mixed", [new(1, "defensive"), new(34, "random"), new(67, "aggressive")])
    ];

    public static int[][] DefaultMatrix() => Enumerable.Range(0, 5)
        .Select(a => Enumerable.Range(0, 5).Select(b => new[] { 0, 6, 3, -3, -6 }[(b - a + 5) % 5]).ToArray()).ToArray();

    public static object Config() => new
    {
        variant = 9,
        actions = new[] { 0, 1, 2, 3, 4 },
        states = 5,
        payoffMatrix = DefaultMatrix(),
        scenarios = Scenarios,
        validationMatchesPerScenario = ValidationMatchesPerScenario,
        defaults = new { algorithm = "coevolution", populationSize = 40, generations = 40, mutationRate = .12, crossoverRate = .85, seed = 9, repeats = 3 },
        limits = new { populationSize = new { min = 10, max = 80 }, generations = new { min = 5, max = 80 }, mutationRate = new { min = 0, max = 1 }, crossoverRate = new { min = 0, max = 1 }, seed = new { min = 0, max = 1_000_000 }, repeats = new { min = 1, max = 5 }, payoff = new { min = -10, max = 10 } },
        model = new
        {
            policy = new { uk = "П’ять генів: попередня дія суперника (0–4) визначає наступну дію агента. На початку обидві попередні дії дорівнюють початковому стану сценарію.", en = "Five genes: the opponent's previous action (0–4) determines the agent's next action. Both previous actions initially equal the scenario's initial state." },
            payoffs = new { uk = "Демонстраційна гра двох агентів із нульовою сумою: рядковий агент отримує M[a,b], стовпчиковий — протилежне значення. Числа матриці й правила шаблонів — явно задані припущення реалізації, оскільки документ не задає конкретну матрицю.", en = "A two-agent zero-sum demonstration: the row agent receives M[a,b], the column agent receives its negative. Matrix values and template rules are explicit implementation assumptions; the assignment supplies no numeric matrix." },
            opponents = new { uk = "Агресивний шаблон обирає найкращу відповідь на попередню дію агента; оборонний — мінімаксну дію, зберігаючи попередню при рівності; випадковий рівномірно обирає 0–4.", en = "Aggressive chooses a best response to the agent's previous action; defensive chooses a minimax action, retaining its previous action on a tie; random samples 0–4 uniformly." },
            training = new { uk = "Коеволюція: дві конкурентні популяції, п’ять шаблонних матчів і два матчі проти іншої популяції для оцінки особини. Сталий стан: одна популяція, п’ять шаблонних матчів, поодинока заміна найгіршого. Обсяг роботи різний і вимірюється окремо.", en = "Coevolution: two competing populations; each evaluation uses five template matches and two opposing-population matches. Steady state: one population, five template matches and one-at-a-time worst-member replacement. Work budgets differ and are measured explicitly." },
            fitness = new { uk = "Середній виграш за хід у навчальних матчах. Крива коеволюції може коливатися, оскільки популяція суперників змінюється.", en = "Mean reward per turn in training matches. Coevolution fitness may fluctuate as the opponent population evolves." },
            winningStrategies = new { uk = "Кількість різних хромосом у фінальній популяції рядкового агента, які виграли понад 50% із 50 відкладених матчів. Найкраща стратегія вибирається за навчальною оцінкою до валідації.", en = "Distinct final row-population chromosomes winning more than 50% of 50 held-out matches. The best strategy is selected by training fitness before validation." },
            roughness = new { uk = "Середній модуль зміни ковзного середнього виграшу з вікном 5 ходів; початкове вікно скорочене. Крива усереднена за 10 матчами. Менше значення означає плавнішу реакцію, а не обов’язково кращу стратегію.", en = "Mean absolute change of the trailing 5-turn mean reward, using shorter initial windows, on the curve averaged over 10 matches. Lower means a smoother response, not necessarily a better strategy." },
            resources = new { uk = "Час, оцінки особин і змодельовані ходи включають навчання та валідацію. Пам’ять процесу не вимірюється. Реактивна стратегія реагує на дії суперника; під час відкладеного матчу гени не змінюються.", en = "Time, individual evaluations and simulated turns include training and validation. Process memory is not measured. A reactive policy responds to opponent actions; its genes stay fixed during held-out matches." }
        }
    };

    public static string? Validate(RunRequest r)
    {
        if (r.Algorithm is not ("coevolution" or "steady-state")) return "Невідомий алгоритм. Оберіть coevolution або steady-state.";
        if (r.PopulationSize is < 10 or > 80) return "Розмір популяції має бути від 10 до 80.";
        if (r.Generations is < 5 or > 80) return "Кількість поколінь має бути від 5 до 80.";
        if (!double.IsFinite(r.MutationRate) || r.MutationRate is < 0 or > 1) return "Ймовірність мутації має бути від 0 до 1.";
        if (!double.IsFinite(r.CrossoverRate) || r.CrossoverRate is < 0 or > 1) return "Ймовірність схрещування має бути від 0 до 1.";
        if (r.Seed is < 0 or > 1_000_000) return "Seed має бути від 0 до 1000000.";
        if (r.PayoffMatrix is not null && (r.PayoffMatrix.Length != 5 || r.PayoffMatrix.Any(row => row is null || row.Length != 5 || row.Any(value => value is < -10 or > 10)))) return "Платіжна матриця має містити 5×5 цілих чисел від -10 до 10.";
        return null;
    }

    public static RunResult Run(RunRequest r)
    {
        var started = Stopwatch.GetTimestamp();
        var matrix = (r.PayoffMatrix ?? DefaultMatrix()).Select(row => row.ToArray()).ToArray();
        var random = new Random(r.Seed);
        var work = new Work(new TemplateRules(matrix));
        var population = MakePopulation(r.PopulationSize, random);
        var history = new List<GenerationPoint>();
        double[] fitness;
        if (r.Algorithm == "coevolution")
        {
            var opponents = MakePopulation(r.PopulationSize, random);
            double[]? otherFitness = null;
            double[]? previousFitness = null;
            fitness = [];
            for (var generation = 0; generation <= r.Generations; generation++)
            {
                // Freeze both opposing samples before either population is evaluated.
                var peersForA = SamplePeers(opponents, otherFitness, random);
                var peersForB = SamplePeers(population, previousFitness, random);
                fitness = population.Select(policy => TrainingFitness(policy, true, peersForA, matrix, r.Seed, work)).ToArray();
                var newOtherFitness = opponents.Select(policy => TrainingFitness(policy, false, peersForB, matrix, r.Seed, work)).ToArray();
                history.Add(Point(generation, population, fitness));
                if (generation == r.Generations) break;
                // Elitism preserves one policy in each population, while opponents keep changing.
                population = Breed(population, fitness, r, random);
                opponents = Breed(opponents, newOtherFitness, r, random);
                previousFitness = null; // The elite remains first in the newly bred population.
                otherFitness = null;
            }
        }
        else
        {
            fitness = population.Select(policy => TrainingFitness(policy, true, null, matrix, r.Seed, work)).ToArray();
            history.Add(Point(0, population, fitness));
            for (var generation = 1; generation <= r.Generations; generation++)
            {
                // One child is evaluated and inserted at a time; generations are reporting batches.
                for (var step = 0; step < r.PopulationSize; step++)
                {
                    var child = Child(population[Tournament(fitness, random)], population[Tournament(fitness, random)], r, random);
                    var value = TrainingFitness(child, true, null, matrix, r.Seed, work);
                    var worst = MinimumIndex(fitness);
                    if (value > fitness[worst] || (value == fitness[worst] && !population.Any(p => Key(p) == Key(child))))
                    {
                        population[worst] = child;
                        fitness[worst] = value;
                    }
                }
                history.Add(Point(generation, population, fitness));
            }
        }

        var bestIndex = MaximumIndex(fitness);
        var bestStrategy = population[bestIndex].ToArray();
        var trainingEvaluations = work.Evaluations;
        var uniquePolicies = population.GroupBy(Key).Select(group => group.First()).ToArray();
        var winning = 0;
        Validation? bestValidation = null;
        foreach (var policy in uniquePolicies)
        {
            var validation = ValidatePolicy(policy, matrix, r.Seed, work, Key(policy) == Key(bestStrategy));
            if (validation.Wins > Scenarios.Length * ValidationMatchesPerScenario / 2) winning++;
            if (Key(policy) == Key(bestStrategy)) bestValidation = validation;
        }
        var result = bestValidation!;
        return new RunResult(r.Algorithm!, r.Seed, Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            bestStrategy, fitness[bestIndex], 100.0 * result.Wins / (Scenarios.Length * ValidationMatchesPerScenario),
            result.Wins, result.Draws, result.Losses, winning, uniquePolicies.Length, work.Evaluations, work.Turns,
            trainingEvaluations, work.Evaluations - trainingEvaluations, work.Matches, history.ToArray(), result.Scenarios);
    }

    public static ComparisonResult Compare(RunRequest r)
    {
        var summaries = new List<AlgorithmSummary>();
        foreach (var algorithm in new[] { "coevolution", "steady-state" })
        {
            var runs = Enumerable.Range(0, r.Repeats).Select(i => Run(r with { Algorithm = algorithm, Seed = r.Seed + i })).ToArray();
            var mean = runs.Average(run => run.WinRatePct);
            var standardDeviation = runs.Length < 2 ? 0 : Math.Sqrt(runs.Sum(run => Math.Pow(run.WinRatePct - mean, 2)) / (runs.Length - 1));
            summaries.Add(new AlgorithmSummary(algorithm, mean, standardDeviation, runs.Average(run => run.ElapsedMs), runs.Average(run => run.WinningStrategies), runs.Average(run => run.Evaluations), runs.Average(run => run.SimulatedTurns), runs));
        }
        return new ComparisonResult(new { r.PopulationSize, r.Generations, r.MutationRate, r.CrossoverRate, r.Seed, payoffMatrix = r.PayoffMatrix ?? DefaultMatrix() }, r.Repeats, summaries.ToArray());
    }

    private static int[][] MakePopulation(int size, Random random) => Enumerable.Range(0, size).Select(_ => Enumerable.Range(0, 5).Select(_ => random.Next(5)).ToArray()).ToArray();
    private static string Key(int[] policy) => string.Concat(policy.Select(gene => (char)('0' + gene)));
    private static GenerationPoint Point(int generation, int[][] population, double[] fitness) => new(generation, fitness.Max(), 100.0 * population.Select(Key).Distinct().Count() / population.Length);
    private static int MaximumIndex(double[] values) { var best = 0; for (var i = 1; i < values.Length; i++) if (values[i] > values[best]) best = i; return best; }
    private static int MinimumIndex(double[] values) { var worst = 0; for (var i = 1; i < values.Length; i++) if (values[i] < values[worst]) worst = i; return worst; }
    private static int Tournament(double[] fitness, Random random)
    {
        var best = random.Next(fitness.Length);
        for (var i = 1; i < 3; i++) { var candidate = random.Next(fitness.Length); if (fitness[candidate] > fitness[best]) best = candidate; }
        return best;
    }
    private static int[] Child(int[] first, int[] second, RunRequest r, Random random)
    {
        var child = first.ToArray();
        if (random.NextDouble() < r.CrossoverRate)
        {
            var cut = random.Next(1, 5);
            for (var gene = cut; gene < 5; gene++) child[gene] = second[gene];
        }
        for (var gene = 0; gene < 5; gene++) if (random.NextDouble() < r.MutationRate) child[gene] = random.Next(5);
        return child;
    }
    private static int[][] Breed(int[][] population, double[] fitness, RunRequest r, Random random)
    {
        var next = new int[population.Length][];
        next[0] = population[MaximumIndex(fitness)].ToArray();
        for (var i = 1; i < next.Length; i++) next[i] = Child(population[Tournament(fitness, random)], population[Tournament(fitness, random)], r, random);
        return next;
    }
    private static int[][] SamplePeers(int[][] population, double[]? fitness, Random random)
    {
        var best = fitness is null ? 0 : MaximumIndex(fitness);
        var other = random.Next(population.Length - 1);
        if (other >= best) other++;
        return [population[best].ToArray(), population[other].ToArray()];
    }

    private static double TrainingFitness(int[] policy, bool rowAgent, int[][]? peers, int[][] matrix, int seed, Work work)
    {
        work.Evaluations++;
        var totalReward = 0;
        var totalTurns = 0;
        for (var scenario = 0; scenario < Scenarios.Length; scenario++)
        {
            var match = Play(policy, rowAgent, Scenarios[scenario], Mix(seed, 101 + scenario), matrix, null, false, work);
            totalReward += match.Reward;
            totalTurns += Scenarios[scenario].Turns;
        }
        if (peers is not null)
        {
            for (var i = 0; i < peers.Length; i++)
            {
                var match = Play(policy, rowAgent, Scenarios[i], Mix(seed, 201 + i), matrix, peers[i], false, work);
                totalReward += match.Reward;
                totalTurns += Scenarios[i].Turns;
            }
        }
        return (double)totalReward / totalTurns;
    }

    private static Validation ValidatePolicy(int[] policy, int[][] matrix, int seed, Work work, bool details)
    {
        work.Evaluations++;
        var wins = 0; var draws = 0; var losses = 0;
        var results = new List<ScenarioResult>();
        for (var s = 0; s < Scenarios.Length; s++)
        {
            var scenario = Scenarios[s];
            var scenarioWins = 0; var scenarioDraws = 0; var scenarioLosses = 0;
            var totalReward = 0;
            var rewardCurve = details ? new double[scenario.Turns] : [];
            MatchTurn[] replay = [];
            for (var repetition = 0; repetition < ValidationMatchesPerScenario; repetition++)
            {
                // Same held-out random numbers for all policies and algorithms; disjoint from training seeds.
                var match = Play(policy, true, scenario, Mix(seed, 2_000_000 + s * 100 + repetition), matrix, null, details, work);
                if (match.Reward > 0) scenarioWins++; else if (match.Reward < 0) scenarioLosses++; else scenarioDraws++;
                totalReward += match.Reward;
                if (details)
                {
                    for (var t = 0; t < scenario.Turns; t++) rewardCurve[t] += (double)match.Trace[t].Reward / ValidationMatchesPerScenario;
                    if (repetition == 0) replay = match.Trace;
                }
            }
            wins += scenarioWins; draws += scenarioDraws; losses += scenarioLosses;
            if (details) results.Add(new ScenarioResult(scenario.Id, scenario.NameUk, scenario.NameEn, scenario.Turns, scenario.Opponent, 100.0 * scenarioWins / ValidationMatchesPerScenario, scenarioWins, scenarioDraws, scenarioLosses, (double)totalReward / (scenario.Turns * ValidationMatchesPerScenario), Roughness(rewardCurve), rewardCurve, replay));
        }
        return new Validation(wins, draws, losses, results.ToArray());
    }

    private static MatchResult Play(int[] policy, bool rowAgent, Scenario scenario, int seed, int[][] matrix, int[]? peer, bool trace, Work work)
    {
        work.Matches++;
        work.Turns += scenario.Turns;
        var random = new Random(seed);
        var previousRow = scenario.InitialState;
        var previousColumn = scenario.InitialState;
        var total = 0;
        var steps = trace ? new MatchTurn[scenario.Turns] : [];
        var segment = 0;
        for (var turn = 1; turn <= scenario.Turns; turn++)
        {
            while (segment + 1 < scenario.Segments.Length && scenario.Segments[segment + 1].FromTurn <= turn) segment++;
            var template = scenario.Segments[segment].Template;
            var state = rowAgent ? previousColumn : previousRow;
            var action = policy[state];
            var opponentAction = peer is null
                ? TemplateAction(template, !rowAgent, rowAgent ? previousRow : previousColumn, rowAgent ? previousColumn : previousRow, work.Rules, random)
                : peer[rowAgent ? previousRow : previousColumn];
            var row = rowAgent ? action : opponentAction;
            var column = rowAgent ? opponentAction : action;
            var reward = rowAgent ? matrix[row][column] : -matrix[row][column];
            total += reward;
            if (trace) steps[turn - 1] = new MatchTurn(turn, state, action, opponentAction, reward, total, peer is null ? template : "evolving-peer");
            previousRow = row; previousColumn = column;
        }
        return new MatchResult(total, steps);
    }

    private static int TemplateAction(string template, bool rowAgent, int opponentPrevious, int ownPrevious, TemplateRules rules, Random random)
    {
        if (template == "random") return random.Next(5);
        var actor = rowAgent ? 0 : 1;
        return template == "aggressive" ? rules.Aggressive[actor, opponentPrevious, ownPrevious] : rules.Defensive[actor, ownPrevious];
    }

    private static double Roughness(double[] curve)
    {
        if (curve.Length < 2) return 0;
        var sum = 0.0; var variation = 0.0; var previousMean = 0.0;
        for (var t = 0; t < curve.Length; t++)
        {
            sum += curve[t];
            if (t >= 5) sum -= curve[t - 5];
            var mean = sum / Math.Min(t + 1, 5);
            if (t > 0) variation += Math.Abs(mean - previousMean);
            previousMean = mean;
        }
        return variation / (curve.Length - 1);
    }

    private static int Mix(int seed, int salt) => unchecked((seed * 73856093) ^ (salt * 19349663));
    // Response tables depend only on the request matrix, not on the chromosome.
    // Precompute them once to keep workload bounded without changing game semantics.
    private sealed class TemplateRules
    {
        public readonly int[,,] Aggressive = new int[2, 5, 5];
        public readonly int[,] Defensive = new int[2, 5];
        public TemplateRules(int[][] matrix)
        {
            for (var actor = 0; actor < 2; actor++)
            {
                var defensiveValues = new int[5];
                for (var action = 0; action < 5; action++)
                {
                    defensiveValues[action] = Enumerable.Range(0, 5).Min(other => actor == 0 ? matrix[action][other] : -matrix[other][action]);
                }
                for (var previous = 0; previous < 5; previous++) Defensive[actor, previous] = Choose(defensiveValues, previous);
                for (var opponent = 0; opponent < 5; opponent++)
                {
                    var values = Enumerable.Range(0, 5).Select(action => actor == 0 ? matrix[action][opponent] : -matrix[opponent][action]).ToArray();
                    for (var previous = 0; previous < 5; previous++) Aggressive[actor, opponent, previous] = Choose(values, previous);
                }
            }
        }
        private static int Choose(int[] values, int previous)
        {
            var best = values.Max();
            return values[previous] == best ? previous : Array.IndexOf(values, best);
        }
    }
    private sealed class Work(TemplateRules rules) { public readonly TemplateRules Rules = rules; public long Evaluations; public long Matches; public long Turns; }
    private sealed record MatchResult(int Reward, MatchTurn[] Trace);
    private sealed record Validation(int Wins, int Draws, int Losses, ScenarioResult[] Scenarios);
}
