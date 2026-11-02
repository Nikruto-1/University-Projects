namespace BeeProduction;

public static class BeeOptimizer
{
    private struct Source
    {
        public double Resources, Hours, Profit;
        public int Trials;
    }

    // Explicit PRNG avoids dependence on System.Random implementation or shared state.
    private struct SplitMix64
    {
        private ulong state;
        public SplitMix64(int seed) => state = (ulong)seed;
        private ulong Next()
        {
            ulong z = (state += 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
        public double Unit() => (Next() >> 11) * (1.0 / 9007199254740992.0);
        public int Index(int count)
        {
            ulong bound = (ulong)count;
            ulong threshold = unchecked(0UL - bound) % bound;
            ulong value;
            do value = Next(); while (value < threshold);
            return (int)(value % bound);
        }
    }

    public static CoreResult Optimize(Settings settings)
    {
        settings.Validate();
        var random = new SplitMix64(settings.Seed);
        var population = new Source[settings.Sources];
        var weights = new double[settings.Sources];
        var history = new HistoryEntry[settings.Iterations + 1];
        long evaluations = 0;
        int scouts = 0, lastImprovement = 0;
        Solution best = new(10, 1, double.NegativeInfinity);

        Source RandomSource()
        {
            double r = 10 + random.Unit() * (settings.ResourceMax - 10);
            double t = 1 + random.Unit() * (settings.HoursMax - 1);
            evaluations++;
            return new Source { Resources = r, Hours = t, Profit = ProfitModel.Evaluate(r, t, settings.FixedCost) };
        }
        void Archive(Source source, int cycle)
        {
            if (source.Profit <= best.Profit) return;
            best = new Solution(source.Resources, source.Hours, source.Profit);
            lastImprovement = cycle;
        }
        void Visit(int index, int cycle)
        {
            int other = random.Index(settings.Sources - 1);
            if (other >= index) other++;
            int coordinate = random.Index(2);
            double phi = 2 * random.Unit() - 1;
            Source current = population[index];
            double r = current.Resources, t = current.Hours;
            // A neighbour changes exactly one coordinate with a distinct source k.
            if (coordinate == 0)
                r = Math.Clamp(r + phi * (r - population[other].Resources), 10, settings.ResourceMax);
            else
                t = Math.Clamp(t + phi * (t - population[other].Hours), 1, settings.HoursMax);
            double profit = ProfitModel.Evaluate(r, t, settings.FixedCost);
            evaluations++;
            if (profit > current.Profit)
            {
                population[index] = new Source { Resources = r, Hours = t, Profit = profit };
                Archive(population[index], cycle);
            }
            else population[index].Trials++;
        }
        void Capture(int cycle)
        {
            double mean = 0;
            foreach (Source source in population) mean += source.Profit;
            history[cycle] = new HistoryEntry(cycle, best.Profit, mean / settings.Sources,
                best.Resources, best.Hours, scouts, evaluations);
        }

        for (int i = 0; i < population.Length; i++)
        {
            population[i] = RandomSource();
            Archive(population[i], 0);
        }
        Solution initialBest = best;
        Capture(0);
        for (int cycle = 1; cycle <= settings.Iterations; cycle++)
        {
            // N employed bees and N onlookers; a scout is a temporary role.
            for (int i = 0; i < population.Length; i++) Visit(i, cycle);
            // Standard fitness for minimization f=-profit: all weights are positive.
            // This probability snapshot is taken after the employed phase.
            double totalWeight = 0;
            for (int i = 0; i < population.Length; i++)
            {
                double profit = population[i].Profit;
                weights[i] = profit >= 0 ? 1 + profit : 1 / (1 - profit);
                totalWeight += weights[i];
            }
            for (int bee = 0; bee < population.Length; bee++)
            {
                double target = random.Unit() * totalWeight;
                int selected = population.Length - 1;
                for (int i = 0; i < population.Length; i++)
                {
                    target -= weights[i];
                    if (target < 0) { selected = i; break; }
                }
                Visit(selected, cycle);
            }
            // Chosen ABC variant: replace every abandoned source (not only one).
            // Best-ever solutions are retained separately from the current sources.
            for (int i = 0; i < population.Length; i++)
            {
                if (population[i].Trials < settings.Limit) continue;
                population[i] = RandomSource();
                scouts++;
                Archive(population[i], cycle);
            }
            Capture(cycle);
        }
        return new CoreResult(best, initialBest, history, evaluations, scouts, lastImprovement);
    }
}
