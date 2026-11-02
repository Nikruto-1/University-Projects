namespace TechDiscovery;

/// <summary>Author-curated learning order, with official documentation for every topic.</summary>
public static class RoadmapCatalog
{
    public static readonly RoadmapNode[] Nodes;
    public static readonly RoadmapTrack[] Tracks;
    public static readonly string[] FoundationIds;

    static RoadmapCatalog()
    {
        var nodes = new List<RoadmapNode>();
        var tracks = new List<RoadmapTrack>();
        void Add(string id, string? track, string en, string uk, string descriptionEn, string descriptionUk, string url, string prerequisite, string kind = "core") =>
            nodes.Add(new(id, track, new(en, uk), new(descriptionEn, descriptionUk), prerequisite.Length == 0 ? [] : [prerequisite], url, kind));
        Add("foundation-syntax", null, "C# syntax and tooling", "Синтаксис C# та інструменти", "Use the .NET CLI, variables, control flow and methods.", "Опануйте .NET CLI, змінні, керування потоком і методи.", "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/", "", "foundation");
        Add("foundation-oop", null, "Objects and interfaces", "Об’єкти та інтерфейси", "Model classes, interfaces, encapsulation and exceptions.", "Моделюйте класи, інтерфейси, інкапсуляцію й винятки.", "https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/object-oriented/", "foundation-syntax", "foundation");
        Add("foundation-collections", null, "Collections and generics", "Колекції та узагальнення", "Choose typed collections and understand generic APIs.", "Обирайте типізовані колекції й розумійте узагальнені API.", "https://learn.microsoft.com/en-us/dotnet/standard/collections/", "foundation-oop", "foundation");
        Add("foundation-linq", null, "LINQ and data transformations", "LINQ і перетворення даних", "Filter, project, group and order typed data.", "Фільтруйте, перетворюйте, групуйте й упорядковуйте типізовані дані.", "https://learn.microsoft.com/en-us/dotnet/csharp/linq/", "foundation-collections", "foundation");
        Add("foundation-async", null, "Async and cancellation", "Async і скасування", "Use tasks, await and cancellation for I/O-bound work.", "Використовуйте завдання, await і скасування для операцій вводу-виводу.", "https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/", "foundation-linq", "foundation");
        Add("foundation-testing", null, "Git, tests and a small C# project", "Git, тести й невеликий C#-проєкт", "Keep changes in Git and verify behavior with unit tests.", "Зберігайте зміни в Git і перевіряйте поведінку модульними тестами.", "https://learn.microsoft.com/en-us/dotnet/core/testing/", "foundation-async", "foundation");
        FoundationIds = nodes.Select(node => node.Id).ToArray();
        void Track(string id, string en, string uk, string descriptionEn, string descriptionUk, (string Key, string En, string Uk, string DescEn, string DescUk, string Url)[] topics)
        {
            var previous = FoundationIds[^1];
            var ids = new List<string>();
            foreach (var topic in topics)
            {
                var nodeId = id + "-" + topic.Key;
                Add(nodeId, id, topic.En, topic.Uk, topic.DescEn, topic.DescUk, topic.Url, previous, topic.Key == "project" ? "project" : "core");
                ids.Add(nodeId); previous = nodeId;
            }
            tracks.Add(new(id, new(en, uk), new(descriptionEn, descriptionUk), ids.ToArray()));
        }
        Track("web", "Web development", "Веброзробка", "Build and deliver an ASP.NET Core application.", "Створіть і розгорніть застосунок ASP.NET Core.",
        [
            ("http", "HTTP and web fundamentals", "HTTP та основи вебу", "Understand requests, responses, status codes and HTTPS.", "Зрозумійте запити, відповіді, коди стану та HTTPS.", "https://learn.microsoft.com/en-us/aspnet/core/fundamentals/"),
            ("aspnet", "ASP.NET Core APIs and DI", "API ASP.NET Core та DI", "Create endpoints, validate input and inject services.", "Створюйте кінцеві точки, перевіряйте ввід і впроваджуйте сервіси.", "https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/overview"),
            ("data", "SQL and Entity Framework Core", "SQL та Entity Framework Core", "Model data, query it and manage schema migrations.", "Моделюйте дані, запити й міграції схеми.", "https://learn.microsoft.com/en-us/ef/core/"),
            ("security", "Authentication and authorization", "Автентифікація й авторизація", "Protect endpoints and data with appropriate access policies.", "Захищайте кінцеві точки й дані належними політиками доступу.", "https://learn.microsoft.com/en-us/aspnet/core/security/"),
            ("tests", "Integration tests", "Інтеграційні тести", "Test HTTP contracts and application behavior together.", "Перевіряйте HTTP-контракти й поведінку застосунку разом.", "https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests"),
            ("project", "Publish a small web service", "Опублікуйте невеликий вебсервіс", "Deliver a validated API with persistence, access control and tests.", "Розгорніть перевірений API зі збереженням даних, контролем доступу й тестами.", "https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/")
        ]);
        Track("desktop", "Desktop development", "Настільна розробка", "Build a Windows desktop application using WPF and MVVM.", "Створіть Windows-застосунок на WPF і MVVM.",
        [
            ("xaml", "WPF and XAML on Windows", "WPF і XAML у Windows", "Learn the Windows-only UI framework, controls and layouts.", "Опануйте UI-фреймворк для Windows, елементи керування й компонування.", "https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview/"),
            ("binding", "Data binding and validation", "Прив’язування даних і валідація", "Connect observable state to UI properties.", "Пов’язуйте спостережуваний стан із властивостями UI.", "https://learn.microsoft.com/en-us/dotnet/desktop/wpf/data/"),
            ("mvvm", "MVVM and commands", "MVVM і команди", "Separate views, view models and domain behavior.", "Розділіть подання, моделі подання й предметну поведінку.", "https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/"),
            ("data", "Local persistence and async UI", "Локальні дані й async UI", "Persist local data while keeping interaction responsive.", "Зберігайте локальні дані й підтримуйте чутливий інтерфейс.", "https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/threading-model"),
            ("tests", "View model tests", "Тести моделей подання", "Verify commands and state without depending on windows.", "Перевіряйте команди й стан без залежності від вікон.", "https://learn.microsoft.com/en-us/dotnet/core/testing/"),
            ("project", "Package a desktop organizer", "Пакуйте настільний органайзер", "Create, test and publish a small Windows application.", "Створіть, перевірте й опублікуйте невеликий Windows-застосунок.", "https://learn.microsoft.com/en-us/dotnet/core/deploying/")
        ]);
        Track("security", "Cybersecurity", "Кібербезпека", "Learn defensive application security in the C# ecosystem.", "Опануйте захисну безпеку застосунків в екосистемі C#.",
        [
            ("threats", "Threat modeling", "Моделювання загроз", "Identify assets, trust boundaries and abuse cases.", "Визначайте активи, межі довіри й сценарії зловживання.", "https://learn.microsoft.com/en-us/azure/well-architected/security/secure-development-lifecycle"),
            ("validation", "Secure input and output", "Безпечні ввід і вивід", "Prevent injection and XSS through validation and encoding.", "Запобігайте ін’єкціям і XSS через валідацію й кодування.", "https://learn.microsoft.com/en-us/aspnet/core/security/cross-site-scripting"),
            ("identity", "Identity and least privilege", "Ідентичність і найменші привілеї", "Use authentication, authorization and explicit access policies.", "Використовуйте автентифікацію, авторизацію й явні політики доступу.", "https://learn.microsoft.com/en-us/aspnet/core/security/authorization/introduction"),
            ("crypto", "Secrets and data protection", "Секрети й захист даних", "Use platform data protection and managed secret storage.", "Використовуйте захист даних платформи й кероване сховище секретів.", "https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/introduction"),
            ("testing", "Defensive security checks", "Захисні перевірки безпеки", "Test access boundaries, error handling and dependency hygiene.", "Перевіряйте межі доступу, обробку помилок і стан залежностей.", "https://learn.microsoft.com/en-us/aspnet/core/security/"),
            ("project", "Harden a C# application", "Захистіть C#-застосунок", "Document threats and add tests for critical access rules.", "Задокументуйте загрози й додайте тести критичних правил доступу.", "https://learn.microsoft.com/en-us/security/engineering/")
        ]);
        Track("mobile", "Mobile development", "Мобільна розробка", "Build a .NET MAUI app; iOS builds require a Mac.", "Створіть застосунок .NET MAUI; для збірок iOS потрібен Mac.",
        [
            ("maui", ".NET MAUI and supported platforms", ".NET MAUI та підтримувані платформи", "Explore native UI in C# and XAML; account for platform toolchains.", "Дослідіть нативний UI на C# і XAML та засоби збірки платформ.", "https://learn.microsoft.com/en-us/dotnet/maui/what-is-maui"),
            ("binding", "Layouts, binding and MVVM", "Компонування, прив’язування й MVVM", "Bind view models to cross-platform controls.", "Пов’язуйте моделі подання з кросплатформними елементами керування.", "https://learn.microsoft.com/en-us/dotnet/maui/xaml/fundamentals/mvvm"),
            ("navigation", "Navigation and lifecycle", "Навігація й життєвий цикл", "Manage screen navigation and application state transitions.", "Керуйте навігацією між екранами й переходами стану застосунку.", "https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/shell/navigation"),
            ("data", "HTTP and offline data", "HTTP й автономні дані", "Consume an API and persist essential data locally.", "Використовуйте API й зберігайте потрібні дані локально.", "https://learn.microsoft.com/en-us/dotnet/maui/data-cloud/rest"),
            ("platform", "Device capabilities and testing", "Можливості пристрою й тестування", "Handle permissions and test platform-specific behavior.", "Обробляйте дозволи й перевіряйте поведінку конкретних платформ.", "https://learn.microsoft.com/en-us/dotnet/maui/platform-integration/"),
            ("project", "Build a mobile learning tracker", "Створіть мобільний трекер навчання", "Combine navigation, local data and tests in a mobile project.", "Поєднайте навігацію, локальні дані й тести в мобільному проєкті.", "https://learn.microsoft.com/en-us/dotnet/maui/deployment/")
        ]);
        Track("ml", "Machine learning", "Машинне навчання", "Train, evaluate and integrate a model with ML.NET.", "Навчіть, оцініть та інтегруйте модель із ML.NET.",
        [
            ("data", "Data and problem formulation", "Дані й постановка задачі", "Define labels, features and leakage-safe data splits.", "Визначте мітки, ознаки й поділ даних без витоку інформації.", "https://learn.microsoft.com/en-us/dotnet/machine-learning/resources/tasks"),
            ("pipeline", "ML.NET data pipeline", "Конвеєр даних ML.NET", "Load data and choose reproducible transformations.", "Завантажуйте дані й обирайте відтворювані перетворення.", "https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-choose-an-ml-net-algorithm"),
            ("training", "Train a baseline model", "Навчіть базову модель", "Fit a suitable model and compare it with a simple baseline.", "Навчіть придатну модель і порівняйте її з простим базовим методом.", "https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/train-machine-learning-model-ml-net"),
            ("evaluation", "Evaluate and diagnose", "Оцінювання й діагностика", "Use task-appropriate metrics and held-out data.", "Використовуйте належні метрики й відкладені дані.", "https://learn.microsoft.com/en-us/dotnet/machine-learning/resources/metrics"),
            ("serving", "Save and consume a model", "Зберігайте й використовуйте модель", "Integrate a saved model into a tested .NET application.", "Інтегруйте збережену модель в перевірений .NET-застосунок.", "https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/save-load-machine-learning-models-ml-net"),
            ("project", "Deliver an evaluated ML service", "Створіть оцінений ML-сервіс", "Document data, metrics, limitations and a reproducible prediction endpoint.", "Опишіть дані, метрики, обмеження й відтворювану кінцеву точку прогнозування.", "https://learn.microsoft.com/en-us/dotnet/machine-learning/")
        ]);
        Track("devops", "DevOps", "DevOps", "Automate reliable delivery and observation of .NET services.", "Автоматизуйте надійне розгортання й спостереження .NET-сервісів.",
        [
            ("runtime", ".NET build and publish", "Збірка й публікація .NET", "Understand build artifacts and environment configuration.", "Розумійте артефакти збірки й конфігурацію середовища.", "https://learn.microsoft.com/en-us/dotnet/core/deploying/"),
            ("container", "Containers and health checks", "Контейнери й перевірки стану", "Package a .NET service and verify startup behavior.", "Пакуйте .NET-сервіс і перевіряйте його запуск.", "https://learn.microsoft.com/en-us/dotnet/core/docker/introduction"),
            ("ci", "Continuous integration", "Неперервна інтеграція", "Automate restore, build and tests in a CI workflow.", "Автоматизуйте відновлення, збірку й тести в конвеєрі CI.", "https://learn.microsoft.com/en-us/dotnet/devops/dotnet-test-github-action"),
            ("config", "Configuration and secrets", "Конфігурація й секрети", "Separate environment settings from source-controlled code.", "Відокремлюйте налаштування середовища від коду в Git.", "https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/"),
            ("observability", "Logs, metrics and traces", "Журнали, метрики й трасування", "Observe application behavior using OpenTelemetry concepts.", "Спостерігайте за поведінкою застосунку за допомогою концепцій OpenTelemetry.", "https://learn.microsoft.com/en-us/dotnet/core/diagnostics/observability-with-otel"),
            ("project", "Deliver an observable service", "Розгорніть спостережуваний сервіс", "Build a repeatable deployment with checks and useful telemetry.", "Створіть повторюване розгортання з перевірками й корисною телеметрією.", "https://learn.microsoft.com/en-us/dotnet/devops/dotnet-build-github-action")
        ]);
        Nodes = nodes.ToArray(); Tracks = tracks.ToArray();
    }
}
