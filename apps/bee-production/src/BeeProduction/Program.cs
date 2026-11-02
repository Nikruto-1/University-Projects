using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace BeeProduction;

public static class Program
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        try
        {
            if (args.Contains("--help") || args.Contains("-h") || (args.Length > 0 && args[0] == "help"))
            { Help(); return 0; }
            string verb = args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal) ? args[0] : "run";
            int start = args.Length > 0 && args[0] == verb ? 1 : 0;
            Dictionary<string, string> options = Parse(args[start..]);
            if (verb == "selftest")
            {
                if (options.Count != 0) throw new ArgumentException("selftest не приймає параметрів.");
                SelfTests.Run(); return 0;
            }
            if (verb is not ("run" or "experiment")) throw new ArgumentException("Невідома команда. Використайте run, experiment або selftest.");
            bool json = options.ContainsKey("json"), pause = options.ContainsKey("pause");
            if (json && pause) throw new ArgumentException("--pause призначено лише для читання результатів людиною; не поєднуйте з --json.");
            if (!Console.IsOutputRedirected)
            {
                try { Console.Title = "Bee Production — Module 1 / Variant 9"; }
                catch (IOException) { }
            }
            int sources = Integer(options, "sources", verb == "experiment" ? 20 : 30);
            var settings = new Settings(sources, Integer(options, "iterations", 100), Integer(options, "limit", 30),
                Integer(options, "seed", 9), Number(options, "resource-max", 100),
                Number(options, "hours-max", 16), Number(options, "fixed-cost", 100));
            settings.Validate();
            object result;
            if (verb == "run")
            {
                RejectExperimentOptions(options);
                result = ExperimentRunner.Run(settings);
            }
            else
            {
                if (options.ContainsKey("iterations") || options.ContainsKey("resource-max") || options.ContainsKey("seed"))
                    throw new ArgumentException("Для experiment використайте --cycles, --caps і --seed-start замість iterations/resource-max/seed.");
                double[] caps = options.TryGetValue("caps", out string? capText)
                    ? List(capText).Select(ParseDouble).ToArray() : new[] { 20.0, 40, 80 };
                int[] cycles = options.TryGetValue("cycles", out string? cycleText)
                    ? List(cycleText).Select(ParseInteger).ToArray() : new[] { 5, 25, 100, 300 };
                result = ExperimentRunner.Experiment(settings, caps, cycles,
                    Integer(options, "repeats", 10), Integer(options, "seed-start", 0));
            }
            if (options.TryGetValue("output", out string? output)) WriteOutput(result, output);
            if (json) Console.WriteLine(JsonSerializer.Serialize(result, result.GetType(), JsonOptions));
            else if (result is RunResult run) PrintRun(run, Integer(options, "display-step", 0));
            else PrintExperiment((ExperimentResult)result);
            if (!json && options.TryGetValue("output", out string? saved)) Console.WriteLine($"Дані збережено: {Path.GetFullPath(saved)}");
            if (pause)
            {
                if (Console.IsInputRedirected) throw new ArgumentException("--pause потребує інтерактивної консолі.");
                Console.WriteLine("Натисніть Enter, щоб завершити."); Console.ReadLine();
            }
            return 0;
        }
        catch (Exception error) when (error is ArgumentException or FormatException or OverflowException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Помилка: {error.Message}");
            Console.Error.WriteLine("Довідка: BeeProduction --help");
            return 2;
        }
    }

    private static Dictionary<string, string> Parse(string[] args)
    {
        var allowed = new HashSet<string> { "json", "pause", "sources", "iterations", "limit", "seed", "resource-max", "hours-max", "fixed-cost", "caps", "cycles", "repeats", "seed-start", "output", "display-step" };
        var result = new Dictionary<string, string>();
        for (int i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"Очікувався параметр --name, отримано: {args[i]}");
            string name = args[i][2..];
            if (!allowed.Contains(name)) throw new ArgumentException($"Невідомий параметр: --{name}");
            if (result.ContainsKey(name)) throw new ArgumentException($"Параметр --{name} вказано повторно.");
            string value = "true";
            if (name is not ("json" or "pause"))
            {
                if (++i >= args.Length || args[i].StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"Потрібне значення --{name}.");
                value = args[i];
            }
            result.Add(name, value);
        }
        if (result.ContainsKey("display-step") && Integer(result, "display-step", 0) < 1)
            throw new ArgumentException("display-step: додатне ціле число.");
        return result;
    }
    private static int ParseInteger(string text) => int.Parse(text, NumberStyles.Integer, Invariant);
    private static double ParseDouble(string text) => double.Parse(text, NumberStyles.Float, Invariant);
    private static int Integer(Dictionary<string, string> options, string name, int fallback) =>
        options.TryGetValue(name, out string? value) ? ParseInteger(value) : fallback;
    private static double Number(Dictionary<string, string> options, string name, double fallback) =>
        options.TryGetValue(name, out string? value) ? ParseDouble(value) : fallback;
    private static string[] List(string value)
    {
        string[] parts = value.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Any(string.IsNullOrEmpty)) throw new ArgumentException("Порожній елемент списку.");
        return parts;
    }
    private static void RejectExperimentOptions(Dictionary<string, string> options)
    {
        foreach (string name in new[] { "caps", "cycles", "repeats", "seed-start" })
            if (options.ContainsKey(name)) throw new ArgumentException($"--{name} використовується лише з experiment.");
    }
    private static string F(double value, string format = "F6") => value.ToString(format, Invariant);

    private static void PrintRun(RunResult run, int displayStep)
    {
        Console.WriteLine("BEE PRODUCTION | Модуль 1 | Варіант 9 | Artificial Bee Colony");
        Console.WriteLine("Виконав: Микола Космачевський");
        Console.WriteLine($"Середовище: {run.Runtime}; seed={run.Settings.Seed}");
        Console.WriteLine("Навчальна модель прибутку: " + ProfitModel.Formula);
        Console.WriteLine("Коефіцієнти обрано для прикладу; ресурси та прибуток — в умовних одиницях.");
        Console.WriteLine($"r: [10; {F(run.Settings.ResourceMax, "G")}], t: [1; {F(run.Settings.HoursMax, "G")}] год; fixedCost={F(run.Settings.FixedCost, "G")}");
        Console.WriteLine($"Джерел: {run.Settings.Sources}; зайнятих: {run.Settings.Sources}; спостерігачів: {run.Settings.Sources}; limit={run.Settings.Limit}");
        Console.WriteLine("Розвідник — тимчасова роль при заміні покинутого джерела.");
        Console.WriteLine();
        Console.WriteLine(" Цикл | Найкращий P | Середній P  | Ресурси r | Час t    | Розвідки | Оцінювання");
        Console.WriteLine("------+-------------+-------------+-----------+----------+----------+-----------");
        var milestones = new HashSet<int> { 0, 1, 2, 5, 10, 20, 50, 100, 200, 300, 500, 1000, 2000, 5000, run.Settings.Iterations };
        foreach (HistoryEntry row in run.History)
        {
            bool show = displayStep > 0 ? row.Cycle == 0 || row.Cycle == run.Settings.Iterations || row.Cycle % displayStep == 0 : milestones.Contains(row.Cycle);
            if (!show) continue;
            Console.WriteLine($"{row.Cycle,5} | {F(row.BestProfit, "F4"),11} | {F(row.MeanProfit, "F4"),11} | {F(row.BestResources, "F4"),9} | {F(row.BestHours, "F4"),8} | {row.ScoutVisits,8} | {row.Evaluations,9}");
        }
        Console.WriteLine();
        Console.WriteLine($"Найкраще: r={F(run.Best.Resources)}, t={F(run.Best.Hours)}, P={F(run.Best.Profit)}");
        Console.WriteLine($"Аналітичний еталон: r={F(run.Reference.Resources)}, t={F(run.Reference.Hours)}, P*={F(run.Reference.Profit)}");
        Console.WriteLine($"Абсолютне відхилення: {F(run.AbsoluteGap, "G6")}; час ABC: {F(run.ElapsedMs, "F4")} мс");
        Console.WriteLine("Час охоплює ініціалізацію, пошук та історію; прогрівання, еталон і виведення виключено.");
        Console.WriteLine("Архів показує найкраще знайдене; ABC не гарантує глобального максимуму.");
    }

    private static void PrintExperiment(ExperimentResult result)
    {
        Console.WriteLine("BEE PRODUCTION | Модуль 1 | Варіант 9 | Серія експериментів");
        Console.WriteLine("Виконав: Микола Космачевський");
        Console.WriteLine($"{result.Runtime}; джерел={result.BaseSettings.Sources}; limit={result.BaseSettings.Limit}; t_max={F(result.BaseSettings.HoursMax, "G")}");
        Console.WriteLine($"Запусків: {result.Runs.Length}; seed: {result.SeedStart}–{result.SeedStart + result.Repeats - 1}; SD — вибіркове.");
        Console.WriteLine("Коефіцієнти навчальної моделі обрано для демонстрації, а не надано викладачем.");
        Console.WriteLine();
        Console.WriteLine("r_max | Цикли | Середній P   | SD(P)      | Середній gap | Час ABC, мс");
        Console.WriteLine("------+-------+--------------+------------+--------------+------------");
        foreach (ExperimentSummary row in result.Summaries)
            Console.WriteLine($"{F(row.ResourceMax, "G"),5} | {row.Iterations,5} | {F(row.MeanProfit),12} | {F(row.StdProfit),10} | {F(row.MeanAbsoluteGap, "G6"),12} | {F(row.MeanElapsedMs, "F4"),11}");
        Console.WriteLine();
        Console.WriteLine("gap = P* − P_best; еталон обчислено незалежно поза таймером.");
        Console.WriteLine("Час: ініціалізація + ABC + історія; без прогрівання, еталона та виведення.");
        Console.WriteLine("Повні історії кожного запуску доступні через --json або --output results.json|csv.");
    }

    private static void WriteOutput(object result, string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".json" or ".csv")) throw new ArgumentException("Файл --output повинен мати розширення .json або .csv.");
        string fullPath = Path.GetFullPath(path);
        string? parent = Path.GetDirectoryName(fullPath);
        if (parent != null && !Directory.Exists(parent)) throw new ArgumentException("Папка для --output не існує.");
        if (extension == ".json") File.WriteAllText(fullPath, JsonSerializer.Serialize(result, result.GetType(), JsonOptions), new UTF8Encoding(false));
        else
        {
            IEnumerable<RunResult> runs = result is RunResult run ? new[] { run } : ((ExperimentResult)result).Runs;
            using var writer = new StreamWriter(fullPath, false, new UTF8Encoding(false));
            writer.WriteLine("resourceMax,hoursMax,fixedCost,sources,iterations,limit,seed,cycle,bestProfit,meanProfit,bestResources,bestHours,scoutVisits,evaluations,elapsedMs,referenceProfit");
            foreach (RunResult current in runs)
            foreach (HistoryEntry row in current.History)
                writer.WriteLine(string.Join(',', new[] { F(current.Settings.ResourceMax, "R"), F(current.Settings.HoursMax, "R"), F(current.Settings.FixedCost, "R"), current.Settings.Sources.ToString(Invariant), current.Settings.Iterations.ToString(Invariant), current.Settings.Limit.ToString(Invariant), current.Settings.Seed.ToString(Invariant), row.Cycle.ToString(Invariant), F(row.BestProfit, "R"), F(row.MeanProfit, "R"), F(row.BestResources, "R"), F(row.BestHours, "R"), row.ScoutVisits.ToString(Invariant), row.Evaluations.ToString(Invariant), F(current.ElapsedMs, "R"), F(current.Reference.Profit, "R") }));
        }
    }

    private static void Help() => Console.WriteLine("""
Bee Production — консольний ABC, модуль 1, варіант 9.
Виконав: Микола Космачевський.

Команди:
  BeeProduction run [параметри]             Один запуск (типова команда).
  BeeProduction experiment [параметри]      Серія запусків одним процесом.
  BeeProduction selftest                    Самоперевірка без зовнішніх пакетів.

Спільні параметри:
  --sources N       Число джерел, 2..200 (run:30; experiment:20).
                    Зайнятих бджіл N, спостерігачів N; розвідник — тимчасова роль.
  --limit N         Поріг невдалих спроб, 1..100000 (30).
  --hours-max X     Верхня межа часу, 1..1000 год (16); нижня:1.
  --fixed-cost X    Постійна вартість, -1e9..1e9 (100).
  --json            Повний JSON у stdout, без текстових таблиць.
  --output PATH     Зберегти повні історії у .json або .csv; папка має існувати.
  --pause           Зачекати Enter після текстового виведення (без --json).
  --help            Ця довідка. Дробові числа вводьте з крапкою.

Лише run:
  --iterations N    Цикли, 1..5000 (100); sources × iterations <= 500000.
  --seed N          Seed, 0..1000000000 (9).
  --resource-max X  Верхня межа ресурсів, 10..10000 (100); нижня:10.
  --display-step N  Виводити кожен N-й цикл; типово — вибрані етапи та фінал.

Лише experiment:
  --caps LIST       Межі ресурсів через кому (20,40,80).
  --cycles LIST     Кількості циклів через кому (5,25,100,300).
  --repeats N       Повторів на конфігурацію, 1..100 (10).
  --seed-start N    Перший seed; наступні послідовні (0).
  Не більше 2000 запусків і суми sources × iterations × repeats <= 20000000.

Модель: P(r,t)=10r+40t+0.4rt-0.1r²-4t²-fixedCost, максимум на прямокутнику.
Це обрана навчальна поверхня відгуку, а не коефіцієнти з умови викладача.
Ресурси/прибуток — умовні одиниці; модель наближена до робочого діапазону.
Варіант ABC: зайняті + roulette-спостерігачі + заміна всіх покинутих джерел.
Історія містить цикл0 і всі цикли пошуку; архів найкращого не погіршується.
Таймер: ініціалізація+ABC+історія; без прогрівання, еталона, JSON та I/O.
Аналітичний еталон використовує строгу увігнутість; ABC гарантії оптимуму не має.
У JSON runtime показує фактичне середовище; RollForward=Major дозволяє новіший .NET.

Приклади:
  BeeProduction run --resource-max 40 --iterations 100 --seed 9
  BeeProduction run --json --output result.json
  BeeProduction experiment --output experiments.json
  BeeProduction experiment --caps 20,80 --cycles 25,100 --repeats 3 --json
""");
}
