namespace TechDiscovery;

/// <summary>Author-designed C# learning blocks; preferences and votes are synthetic teaching data.</summary>
public static class ResourceCatalog
{
    public static readonly Category[] Categories =
    [
        new("web", new("Web development", "Веброзробка")),
        new("desktop", new("Desktop development", "Настільна розробка")),
        new("security", new("Cybersecurity", "Кібербезпека")),
        new("mobile", new("Mobile development", "Мобільна розробка")),
        new("ml", new("Machine learning", "Машинне навчання")),
        new("devops", new("DevOps", "DevOps"))
    ];
    public static readonly UserProfile[] Profiles =
    [
        new("beginner", new("C# beginner", "Початківець C#"), new("Build common foundations and discover a specialization.", "Опанувати спільну базу й обрати спеціалізацію.")),
        new("web-developer", new("Web developer", "Веброзробник"), new("Create HTTP APIs and data-driven web applications.", "Створювати HTTP API та вебзастосунки з даними.")),
        new("desktop-developer", new("Desktop developer", "Настільний розробник"), new("Build Windows applications with XAML, binding and MVVM.", "Створювати Windows-застосунки з XAML, прив’язуванням і MVVM.")),
        new("security-engineer", new("Security engineer", "Фахівець із кібербезпеки"), new("Design and test secure C# applications.", "Проєктувати й перевіряти захищені C#-застосунки.")),
        new("mobile-developer", new("Mobile developer", "Мобільний розробник"), new("Build native mobile interfaces with .NET MAUI.", "Створювати нативні мобільні інтерфейси з .NET MAUI.")),
        new("ml-engineer", new("ML engineer", "Інженер машинного навчання"), new("Prepare data, train and evaluate ML.NET models.", "Готувати дані, навчати й оцінювати моделі ML.NET.")),
        new("devops-engineer", new("DevOps engineer", "DevOps-інженер"), new("Package, automate, observe and deploy .NET services.", "Пакувати, автоматизувати, спостерігати й розгортати .NET-сервіси."))
    ];
    public static readonly int[][] PreferenceMatrix =
    [
        [5, 3, 3, 2, 2, 2], [5, 2, 2, 1, 2, 3], [2, 5, 2, 1, 2, 2],
        [3, 2, 5, 1, 2, 4], [2, 2, 2, 5, 1, 2], [2, 2, 2, 1, 5, 2], [3, 1, 4, 1, 2, 5]
    ];
    public static readonly TechResource[] Resources =
    [
        new("csharp-foundations", new("Shared C# foundations", "Спільна база C#"), new("Syntax, OOP, collections, LINQ, async and testing.", "Синтаксис, ООП, колекції, LINQ, async і тестування."), [1,1,1,1,1,1],170,200),
        new("aspnet-apis", new("ASP.NET Core APIs", "API на ASP.NET Core"), new("HTTP, dependency injection and API validation.", "HTTP, впровадження залежностей і валідація API."), [1,0,0.5,0,0,0],180,200,"web"),
        new("web-data", new("Web data and deployment", "Дані й розгортання вебзастосунків"), new("EF Core, authentication, tests and delivery.", "EF Core, автентифікація, тести й розгортання."), [1,0,0,0,0,0.5],150,180,"web"),
        new("wpf-interfaces", new("WPF and XAML", "WPF і XAML"), new("Windows-only desktop interfaces and data binding.", "Настільні інтерфейси для Windows і прив’язування даних."), [0,1,0,0,0,0],85,100,"desktop"),
        new("desktop-mvvm", new("Desktop MVVM project", "Настільний проєкт MVVM"), new("Commands, observable state, async UI and persistence.", "Команди, спостережуваний стан, async UI та збереження даних."), [0,1,0,0.5,0,0],64,80,"desktop"),
        new("secure-coding", new("Secure C# applications", "Захищені C#-застосунки"), new("Threat modeling, validation and defensive testing.", "Моделювання загроз, валідація й захисне тестування."), [0.5,0,1,0,0,0],76,100,"security"),
        new("identity-protection", new("Identity and data protection", "Ідентичність і захист даних"), new("Access control, secrets and safe cryptographic APIs.", "Контроль доступу, секрети й безпечні криптографічні API."), [0,0,1,0,0,0.5],54,60,"security"),
        new("maui-interfaces", new(".NET MAUI interfaces", "Інтерфейси .NET MAUI"), new("Native mobile UI in C# and XAML.", "Нативний мобільний UI на C# і XAML."), [0,0,0,1,0,0],42,50,"mobile"),
        new("mobile-data", new("Mobile data and offline use", "Мобільні дані й автономна робота"), new("HTTP clients, local persistence and a mobile project.", "HTTP-клієнти, локальне збереження даних і мобільний проєкт."), [0.5,0,0,1,0,0],18,20,"mobile"),
        new("mlnet-pipelines", new("ML.NET pipelines", "Конвеєри ML.NET"), new("Data preparation, training and evaluation.", "Підготовка даних, навчання й оцінювання."), [0,0,0,0,1,0],60,80,"ml"),
        new("ml-serving", new("Serving an ML.NET model", "Інтеграція моделі ML.NET"), new("Save a model and expose tested C# predictions.", "Зберегти модель і надавати перевірені прогнози на C#."), [0.5,0,0,0,1,0],8,10,"ml"),
        new("dotnet-containers", new(".NET containers", "Контейнери .NET"), new("Packaging, configuration and health checks.", "Пакування, конфігурація й перевірки стану."), [0.5,0,0,0,0,1],90,100,"devops"),
        new("delivery-observability", new("CI/CD and observability", "CI/CD та спостережуваність"), new("Build pipelines, logs, metrics and traces.", "Конвеєри збірки, журнали, метрики й трасування."), [0,0,0.5,0,0,1],32,40,"devops")
    ];
    // Users x Items teaching example, separate from category interests P.
    // Null is an unknown explicit rating; this synthetic data is not used by RecommendationEngine.
    public static readonly int?[][] ExampleRatings =
    [
        [5, 4, null, 3, null, null, null, 2, null, 2, null, null, null],
        [4, 5, 5, null, null, 4, null, null, null, null, null, 4, null],
        [4, null, null, 5, 5, null, null, 3, null, null, null, null, null],
        [4, 4, null, null, null, 5, 5, null, null, null, null, null, 4],
        [4, null, null, 2, 3, null, null, 5, 5, null, null, null, null],
        [4, null, null, null, null, null, null, null, null, 5, 5, 3, null],
        [4, null, 4, null, null, 4, null, null, null, null, null, 5, 5]
    ];
    public const double PriorWeight = 10;
    public static double GlobalPrior => (double)Resources.Sum(x => x.PositiveVotes) / Resources.Sum(x => x.TotalVotes);
    public static RecommendationRequest DefaultRequest() => new()
    {
        ProfileId = "beginner", PreferenceMatrix = PreferenceMatrix.Select(row => row.ToArray()).ToArray(),
        Algorithm = "hybrid", Alpha = 0.25, TopN = 5, ColdStart = false, ExcludedResourceIds = []
    };
}
