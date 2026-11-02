using System.Diagnostics;

namespace PavilionPlanner;

/// <summary>
/// One mobile unit visits fixed service points in a model pavilion. Point zero
/// is the fixed start; returning to it is an explicit model option.
/// </summary>
public static class AntService
{
    private static readonly Lazy<bool> Warmup = new(() =>
    {
        var points = DefaultPoints();
        var settings = Settings(new RunRequest());
        ExecuteAlgorithm("as", 99, settings, points);
        ExecuteAlgorithm("mmas", 99, settings, points);
        return true;
    }, LazyThreadSafetyMode.ExecutionAndPublication);

    public static void EnsureWarmed() => _ = Warmup.Value;

    public static object Config() => new
    {
        variant = 9,
        implementation = "C# / ASP.NET Core 8",
        pavilion = Bounds(),
        points = DefaultPoints(),
        defaults = new
        {
            algorithm = "as", ants = 30, iterations = 60, alpha = 1.0, beta = 3.0,
            rho = .35, q = 100.0, tauMin = .001, tauMax = 5.0, seed = 9,
            repeats = 10, returnToStart = true
        }
    };

    public static object GenerateLayout(int count, int seed)
    {
        var random = new SeededRandom(seed);
        var occupied = new HashSet<(int, int)> { (8, 8) };
        var points = new PavilionPoint[count];
        points[0] = new(0, "Start", 8, 8);
        for (var i = 1; i < count; i++)
        {
            int x, y;
            do { x = 4 + random.Next(93); y = 4 + random.Next(63); }
            while (!occupied.Add((x, y)));
            points[i] = new(i, $"Service {i:00}", x, y);
        }
        return new { points, pavilion = Bounds() };
    }

    public static string? Validate(RunRequest? request)
    {
        if (request is null) return "Потрібен JSON-об’єкт параметрів.";
        if (request.Algorithm is not ("as" or "mmas")) return "Невідомий алгоритм: оберіть as або mmas.";
        if (request.Ants is < 5 or > 100) return "Кількість мурах має бути від 5 до 100.";
        if (request.Iterations is < 5 or > 250) return "Кількість ітерацій має бути від 5 до 250.";
        if (!InRange(request.Alpha, 0, 5)) return "Alpha має бути від 0 до 5.";
        if (!InRange(request.Beta, 0, 8)) return "Beta має бути від 0 до 8.";
        if (!InRange(request.Rho, .01, .99)) return "Rho має бути від 0,01 до 0,99.";
        if (!InRange(request.Q, .1, 1000)) return "Q має бути від 0,1 до 1000.";
        if (!InRange(request.TauMin, .000001, 100)) return "TauMin має бути від 0,000001 до 100.";
        if (!double.IsFinite(request.TauMax) || request.TauMax <= request.TauMin || request.TauMax > 1000)
            return "TauMax має перевищувати TauMin і бути не більшим за 1000.";
        if (request.Seed is < 0 or > 1_000_000) return "Seed має бути від 0 до 1 000 000.";
        if (request.Repeats is < 1 or > 10) return "Кількість повторів має бути від 1 до 10.";
        if (request.Points is null) return null;
        if (request.Points.Length is < 3 or > 40) return "Потрібно від 3 до 40 точок.";
        for (var i = 0; i < request.Points.Length; i++)
        {
            var point = request.Points[i];
            if (point is null) return "Точка не може бути null.";
            if (point.Id != i) return "Ідентифікатори точок мають послідовно дорівнювати 0, 1, 2…";
            if (string.IsNullOrWhiteSpace(point.Name) || point.Name.Length > 40 || point.Name.Any(char.IsControl))
                return "Назва точки має містити від 1 до 40 символів без керувальних знаків.";
            if (!InRange(point.X, 0, 100) || !InRange(point.Y, 0, 70))
                return "Координати мають бути скінченними: X від 0 до 100, Y від 0 до 70.";
            for (var j = 0; j < i; j++)
                if (Distance(point, request.Points[j]) + 1e-12 < .1)
                    return "Відстань між різними точками має бути не меншою за 0,1 м.";
        }
        return null;
    }

    public static RunResult Run(RunRequest request)
    {
        EnsureWarmed();
        var points = ResolvePoints(request);
        var settings = Settings(request);
        var reference = BuildReference(points, settings.ReturnToStart);
        return RunMeasured(request.Algorithm, request.Seed, settings, points, reference);
    }

    public static ComparisonResult Compare(RunRequest request)
    {
        EnsureWarmed();
        var points = ResolvePoints(request);
        var settings = Settings(request);
        // The exact and greedy references are computed once, outside every
        // method's allocation and timing interval, and shared by this response.
        var reference = BuildReference(points, settings.ReturnToStart);
        var algorithms = new AlgorithmComparison[2];
        for (var algorithmIndex = 0; algorithmIndex < 2; algorithmIndex++)
        {
            var algorithm = algorithmIndex == 0 ? "as" : "mmas";
            var runs = new RunResult[request.Repeats];
            for (var r = 0; r < runs.Length; r++)
                runs[r] = RunMeasured(algorithm, request.Seed + r, settings, points, reference);
            var lengths = runs.Select(r => r.BestLength).ToArray();
            var mean = lengths.Average();
            var sd = lengths.Length < 2 ? 0 : Math.Sqrt(lengths.Sum(x => (x - mean) * (x - mean)) / (lengths.Length - 1));
            var meanHistory = new double[settings.Iterations + 1];
            for (var i = 0; i < meanHistory.Length; i++) meanHistory[i] = runs.Average(r => r.History[i]);
            algorithms[algorithmIndex] = new(algorithm, mean, sd, lengths.Min(), lengths.Max(),
                runs.Average(r => r.ElapsedMs), runs.Average(r => (double)r.AllocatedBytes),
                runs.Average(r => (double)r.WorkingArrayBytes), runs.Average(r => (double)r.LastImprovementIteration),
                reference.ExactLength.HasValue ? runs.Average(r => r.GapPct!.Value) : null,
                runs.Average(r => (double)r.Evaluations), lengths, runs, meanHistory);
        }
        return new(settings, points, request.Repeats, algorithms, reference);
    }

    private static RunResult RunMeasured(string algorithm, int seed, AlgorithmSettings settings,
        PavilionPoint[] points, ReferenceResult reference)
    {
        // No await, JSON serialization, reference solver, or process-wide heap
        // sampling occurs within this synchronous measurement interval.
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        var output = ExecuteAlgorithm(algorithm, seed, settings, points);
        var finished = Stopwatch.GetTimestamp();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        var n = points.Length;
        var route = new int[n + (settings.ReturnToStart ? 1 : 0)];
        Array.Copy(output.BestRoute, route, n);
        if (settings.ReturnToStart) route[n] = 0;
        var pheromone = new double[n][];
        var pheromoneMin = double.PositiveInfinity;
        var pheromoneMax = double.NegativeInfinity;
        for (var i = 0; i < n; i++)
        {
            pheromone[i] = new double[n];
            for (var j = 0; j < n; j++)
            {
                var value = output.Pheromone[i * n + j];
                pheromone[i][j] = value;
                if (i == j) continue; // No self-edge exists in this model.
                pheromoneMin = Math.Min(pheromoneMin, value);
                pheromoneMax = Math.Max(pheromoneMax, value);
            }
        }
        double? gap = reference.ExactLength is > 0
            ? Math.Max(0, 100 * (output.BestLength - reference.ExactLength.Value) / reference.ExactLength.Value)
            : null;
        return new(algorithm, seed, route, output.BestLength, output.InitialLength, output.History,
            (long)settings.Ants * settings.Iterations + 1, output.LastImprovementIteration,
            Stopwatch.GetElapsedTime(started, finished).TotalMilliseconds, allocated,
            WorkingArrayBytes(algorithm, n, settings.Iterations), points, pheromone,
            pheromoneMin, pheromoneMax, reference, gap, settings);
    }

    /// <summary>
    /// Payload of explicit working arrays, not peak RAM or CLR heap size:
    /// distance and pheromone: 16n²; AS delta: +8n²; best/current int routes: 8n;
    /// MMAS iteration-best int route: +4n; visited bool: n; roulette doubles: 8n;
    /// history: 8(I+1). AS=24n²+17n+8(I+1), MMAS=16n²+21n+8(I+1).
    /// Array/object headers, stack, inputs, result serialization and the exact
    /// reference solver are excluded. One candidate buffer is reused by all ants.
    /// </summary>
    private static long WorkingArrayBytes(string algorithm, int n, int iterations) =>
        (algorithm == "as" ? 24L : 16L) * n * n + (algorithm == "as" ? 17L : 21L) * n + 8L * (iterations + 1);

    private readonly record struct AlgorithmOutput(int[] BestRoute, double BestLength,
        double InitialLength, double[] History, double[] Pheromone, int LastImprovementIteration);

    private static AlgorithmOutput ExecuteAlgorithm(string algorithm, int seed,
        AlgorithmSettings settings, PavilionPoint[] points)
    {
        var n = points.Length;
        var isMmas = algorithm == "mmas";
        var distances = DistanceMatrix(points);
        var pheromone = new double[n * n];
        var delta = isMmas ? null : new double[n * n];
        var bestRoute = new int[n];
        var currentRoute = new int[n];
        var iterationBest = isMmas ? new int[n] : null;
        var visited = new bool[n];
        var weights = new double[n];
        var history = new double[settings.Iterations + 1];
        var random = new SeededRandom(seed);
        for (var i = 0; i < n; i++)
        {
            bestRoute[i] = i;
            for (var j = 0; j < n; j++)
                if (i != j) pheromone[i * n + j] = isMmas ? settings.TauMax : 1;
        }
        for (var i = n - 1; i > 1; i--)
        {
            var j = 1 + random.Next(i);
            (bestRoute[i], bestRoute[j]) = (bestRoute[j], bestRoute[i]);
        }
        var bestLength = RouteLength(bestRoute, distances, n, settings.ReturnToStart);
        var initialLength = bestLength;
        var lastImprovement = 0;
        history[0] = bestLength;

        for (var iteration = 1; iteration <= settings.Iterations; iteration++)
        {
            if (delta is not null) Array.Clear(delta);
            var iterationLength = double.PositiveInfinity;
            for (var ant = 0; ant < settings.Ants; ant++)
            {
                Array.Clear(visited);
                visited[0] = true;
                currentRoute[0] = 0;
                for (var step = 1; step < n; step++)
                {
                    var next = SelectNext(currentRoute[step - 1], visited, pheromone,
                        distances, weights, n, settings.Alpha, settings.Beta, ref random);
                    currentRoute[step] = next;
                    visited[next] = true;
                }
                var length = RouteLength(currentRoute, distances, n, settings.ReturnToStart);
                if (length < bestLength)
                {
                    bestLength = length;
                    Array.Copy(currentRoute, bestRoute, n);
                    lastImprovement = iteration;
                }
                if (isMmas && length < iterationLength)
                {
                    iterationLength = length;
                    Array.Copy(currentRoute, iterationBest!, n);
                }
                if (delta is not null)
                    Deposit(delta, currentRoute, settings.Q / length, n, settings.ReturnToStart);
            }
            for (var i = 0; i < pheromone.Length; i++)
                pheromone[i] = (1 - settings.Rho) * pheromone[i] + (delta is null ? 0 : delta[i]);
            if (isMmas)
            {
                // MMAS reinforces only this iteration's best complete route.
                Deposit(pheromone, iterationBest!, settings.Q / iterationLength, n, settings.ReturnToStart);
                for (var i = 0; i < n; i++)
                    for (var j = 0; j < n; j++)
                        if (i != j) pheromone[i * n + j] = Math.Clamp(pheromone[i * n + j], settings.TauMin, settings.TauMax);
            }
            history[iteration] = bestLength;
        }
        return new(bestRoute, bestLength, initialLength, history, pheromone, lastImprovement);
    }

    private static int SelectNext(int current, bool[] visited, double[] pheromone,
        double[] distances, double[] weights, int n, double alpha, double beta, ref SeededRandom random)
    {
        var maxLog = double.NegativeInfinity;
        var remaining = 0;
        for (var j = 0; j < n; j++)
        {
            if (visited[j]) { weights[j] = double.NegativeInfinity; continue; }
            remaining++;
            var tau = pheromone[current * n + j];
            var logTau = alpha == 0 ? 0 : tau > 0 ? alpha * Math.Log(tau) : double.NegativeInfinity;
            var logWeight = logTau - beta * Math.Log(distances[current * n + j]);
            weights[j] = logWeight;
            maxLog = Math.Max(maxLog, logWeight);
        }
        // Very high evaporation can underflow unused AS edges to zero. A
        // uniform choice among available points keeps construction well-defined.
        if (!double.IsFinite(maxLog))
        {
            var selected = random.Next(remaining);
            for (var j = 0; j < n; j++) if (!visited[j] && selected-- == 0) return j;
        }
        var total = 0.0;
        for (var j = 0; j < n; j++)
        {
            weights[j] = visited[j] ? 0 : Math.Exp(weights[j] - maxLog);
            total += weights[j];
        }
        var threshold = random.NextDouble() * total;
        var cumulative = 0.0;
        var fallback = -1;
        for (var j = 0; j < n; j++)
        {
            if (visited[j] || weights[j] <= 0) continue;
            fallback = j;
            cumulative += weights[j];
            if (threshold < cumulative) return j;
        }
        return fallback;
    }

    private static void Deposit(double[] target, int[] route, double amount, int n, bool returnToStart)
    {
        for (var i = 1; i < n; i++) AddEdge(target, route[i - 1], route[i], amount, n);
        if (returnToStart) AddEdge(target, route[n - 1], 0, amount, n);
    }

    private static void AddEdge(double[] target, int from, int to, double amount, int n)
    {
        target[from * n + to] += amount;
        target[to * n + from] += amount;
    }

    private static double RouteLength(int[] route, double[] distances, int n, bool returnToStart)
    {
        var length = 0.0;
        for (var i = 1; i < n; i++) length += distances[route[i - 1] * n + route[i]];
        if (returnToStart) length += distances[route[n - 1] * n];
        return length;
    }

    private static ReferenceResult BuildReference(PavilionPoint[] points, bool returnToStart)
    {
        var n = points.Length;
        var distances = DistanceMatrix(points);
        var visited = new bool[n];
        var greedy = new int[n];
        visited[0] = true;
        for (var step = 1; step < n; step++)
        {
            var current = greedy[step - 1];
            var next = -1;
            var bestDistance = double.PositiveInfinity;
            for (var j = 1; j < n; j++)
                if (!visited[j] && distances[current * n + j] < bestDistance)
                {
                    next = j;
                    bestDistance = distances[current * n + j];
                }
            greedy[step] = next;
            visited[next] = true;
        }
        var nearestLength = RouteLength(greedy, distances, n, returnToStart);
        if (n > 14) return new(nearestLength, null, null);
        var (length, route) = HeldKarp(distances, n, returnToStart);
        return new(nearestLength, length, route);
    }

    private static (double Length, int[] Route) HeldKarp(double[] distances, int n, bool returnToStart)
    {
        var m = n - 1;
        var states = 1 << m;
        var cost = new double[states * m];
        var previous = new short[states * m];
        Array.Fill(cost, double.PositiveInfinity);
        Array.Fill(previous, (short)-1);
        for (var end = 0; end < m; end++) cost[(1 << end) * m + end] = distances[end + 1];
        for (var mask = 1; mask < states; mask++)
            for (var end = 0; end < m; end++)
            {
                if ((mask & (1 << end)) == 0) continue;
                var current = cost[mask * m + end];
                if (!double.IsFinite(current)) continue;
                for (var next = 0; next < m; next++)
                {
                    if ((mask & (1 << next)) != 0) continue;
                    var index = (mask | (1 << next)) * m + next;
                    var candidate = current + distances[(end + 1) * n + next + 1];
                    if (candidate < cost[index])
                    {
                        cost[index] = candidate;
                        previous[index] = (short)end;
                    }
                }
            }
        var full = states - 1;
        var bestEnd = -1;
        var bestLength = double.PositiveInfinity;
        for (var end = 0; end < m; end++)
        {
            var candidate = cost[full * m + end] + (returnToStart ? distances[(end + 1) * n] : 0);
            if (candidate < bestLength) { bestLength = candidate; bestEnd = end; }
        }
        var route = new int[n + (returnToStart ? 1 : 0)];
        var remaining = full;
        var position = n - 1;
        while (bestEnd >= 0)
        {
            route[position--] = bestEnd + 1;
            var oldEnd = bestEnd;
            bestEnd = previous[remaining * m + oldEnd];
            remaining ^= 1 << oldEnd;
        }
        if (returnToStart) route[n] = 0;
        return (bestLength, route);
    }

    private static double[] DistanceMatrix(PavilionPoint[] points)
    {
        var n = points.Length;
        var distances = new double[n * n];
        for (var i = 0; i < n; i++)
            for (var j = i + 1; j < n; j++)
                distances[i * n + j] = distances[j * n + i] = Distance(points[i], points[j]);
        return distances;
    }

    private static double Distance(PavilionPoint a, PavilionPoint b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static bool InRange(double value, double min, double max) => double.IsFinite(value) && value >= min && value <= max;
    private static PavilionBounds Bounds() => new(100, 70, "m");
    private static AlgorithmSettings Settings(RunRequest r) => new(r.Ants, r.Iterations, r.Alpha,
        r.Beta, r.Rho, r.Q, r.TauMin, r.TauMax, r.ReturnToStart);
    private static PavilionPoint[] ResolvePoints(RunRequest r) => r.Points is null
        ? DefaultPoints() : r.Points.Select(p => new PavilionPoint(p.Id, p.Name, p.X, p.Y)).ToArray();

    private static PavilionPoint[] DefaultPoints() =>
    [
        new(0, "Start", 8, 8), new(1, "Welcome", 18, 12), new(2, "Books", 34, 10),
        new(3, "Coffee", 54, 12), new(4, "Design", 80, 10), new(5, "Games", 90, 29),
        new(6, "Technology", 72, 34), new(7, "Fashion", 88, 58), new(8, "Crafts", 60, 60),
        new(9, "Food", 39, 49), new(10, "Souvenirs", 15, 59), new(11, "Information", 22, 31)
    ];

    // A fixed-width value-type PRNG avoids hidden RNG array allocations in the
    // measured interval and makes seeded results independent of CLR Random changes.
    private struct SeededRandom
    {
        private ulong state;
        public SeededRandom(int seed) => state = (ulong)seed + 0x9E3779B97F4A7C15UL;
        private ulong NextUInt64()
        {
            state ^= state >> 12;
            state ^= state << 25;
            state ^= state >> 27;
            return unchecked(state * 2685821657736338717UL);
        }
        public double NextDouble() => (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);
        public int Next(int max)
        {
            var bound = (ulong)max;
            var limit = ulong.MaxValue - ulong.MaxValue % bound;
            ulong value;
            do { value = NextUInt64(); } while (value >= limit);
            return (int)(value % bound);
        }
    }
}
