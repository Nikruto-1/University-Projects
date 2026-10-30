namespace BeeProduction;

public static class SelfTests
{
    public static void Run()
    {
        int checks = 0;
        void Assert(bool condition, string message)
        {
            checks++;
            if (!condition) throw new ArgumentException("Самоперевірка не пройдена: " + message);
        }
        foreach (Settings settings in new[] { new Settings(), new Settings(ResourceMax: 20),
            new Settings(ResourceMax: 40, HoursMax: 3), new Settings(ResourceMax: 10, HoursMax: 1) })
        {
            Solution exact = ProfitModel.AnalyticMaximum(settings);
            for (int i = 0; i <= 40; i++)
            for (int j = 0; j <= 40; j++)
            {
                double r = 10 + (settings.ResourceMax - 10) * i / 40;
                double t = 1 + (settings.HoursMax - 1) * j / 40;
                Assert(ProfitModel.Evaluate(r, t, settings.FixedCost) <= exact.Profit + 1e-8,
                    "аналітичний максимум менший за незалежну сітку");
            }
        }
        Solution reference = ProfitModel.AnalyticMaximum(new Settings());
        Assert(Math.Abs(reference.Resources - 200.0 / 3) < 1e-10, "стаціонарна точка r");
        Assert(Math.Abs(reference.Hours - 25.0 / 3) < 1e-10, "стаціонарна точка t");
        foreach (Settings settings in new[] { new Settings(Sources: 20, Iterations: 80),
            new Settings(Sources: 5, Iterations: 20, Limit: 1, FixedCost: 1e6),
            new Settings(Sources: 3, Iterations: 8, Limit: 1, ResourceMax: 10, HoursMax: 1) })
        {
            CoreResult first = BeeOptimizer.Optimize(settings), second = BeeOptimizer.Optimize(settings);
            Assert(first.Best == second.Best && first.History.SequenceEqual(second.History), "відтворюваність seed");
            Assert(first.History.Length == settings.Iterations + 1, "історія I+1");
            Assert(first.History[0].BestProfit == first.InitialBest.Profit, "початковий архів");
            Assert(first.Evaluations == settings.Sources + 2L * settings.Sources * settings.Iterations + first.ScoutVisits, "лічильник оцінювань");
            Assert(first.Best.Resources >= 10 && first.Best.Resources <= settings.ResourceMax
                && first.Best.Hours >= 1 && first.Best.Hours <= settings.HoursMax, "допустимість архіву");
            for (int i = 1; i < first.History.Length; i++)
                Assert(first.History[i].BestProfit >= first.History[i - 1].BestProfit, "монотонність архіву");
            Assert(first.Best.Profit <= ProfitModel.AnalyticMaximum(settings).Profit + 1e-8, "верхня аналітична межа");
            if (settings.Limit == 1) Assert(first.ScoutVisits > 0, "виконання фази розвідників");
        }
        CoreResult quality = BeeOptimizer.Optimize(new Settings(Sources: 20, Iterations: 100, Seed: 9));
        Assert(reference.Profit - quality.Best.Profit < 0.01, "якість контрольного запуску");
        Console.WriteLine($"Самоперевірка пройдена: {checks} перевірок, 0 помилок.");
    }
}
