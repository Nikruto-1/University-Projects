namespace BeeProduction;

public static class ProfitModel
{
    public const string Formula = "P(r,t)=10r+40t+0.4rt-0.1r²-4t²-fixedCost";
    public const string Assumptions = "Навчальна увігнута модель поверхні відгуку; коефіцієнти обрано для демонстрації, а не надано викладачем. Ресурси — умовні одиниці, час — години, прибуток — умовні грошові одиниці. Модель є наближенням у вибраному робочому діапазоні; додаткових обмежень потужності не задано.";

    public static double Evaluate(double resources, double hours, double fixedCost) =>
        10 * resources + 40 * hours + 0.4 * resources * hours
        - 0.1 * resources * resources - 4 * hours * hours - fixedCost;

    // Strict concavity: Hessian [[-0.2,0.4],[0.4,-8]], determinant 1.44 > 0.
    // The independent reference is never used by the optimizer or inside its timer.
    public static Solution AnalyticMaximum(Settings settings)
    {
        var best = new Solution(10, 1, double.NegativeInfinity);
        void Consider(double r, double t)
        {
            if (r < 10 || r > settings.ResourceMax || t < 1 || t > settings.HoursMax) return;
            double value = Evaluate(r, t, settings.FixedCost);
            if (value > best.Profit) best = new Solution(r, t, value);
        }
        foreach (double r in new[] { 10.0, settings.ResourceMax })
        {
            Consider(r, 1);
            Consider(r, settings.HoursMax);
            Consider(r, Math.Clamp((40 + 0.4 * r) / 8, 1, settings.HoursMax));
        }
        foreach (double t in new[] { 1.0, settings.HoursMax })
            Consider(Math.Clamp((10 + 0.4 * t) / 0.2, 10, settings.ResourceMax), t);
        Consider(200.0 / 3, 25.0 / 3);
        return best;
    }
}
