window.PORTAL_DATA = {
  "repositoryUrl": "https://github.com/Nikruto-1/University-Projects",
  "courses": [
    {
      "id": "computational-technologies",
      "title": {
        "en": "Computational Technologies",
        "uk": "Обчислювальні технології"
      },
      "shortTitle": {
        "en": "Computational Technologies",
        "uk": "Обчислювальні технології"
      },
      "description": {
        "en": "Explore optimization methods through working applications, algorithms, and practical computational problems.",
        "uk": "Методи оптимізації, реалізовані алгоритми та практичні обчислювальні задачі у власних застосунках."
      },
      "category": {
        "en": "Optimization & algorithms",
        "uk": "Оптимізація та алгоритми"
      },
      "icon": "cpu",
      "color": "teal",
      "branchUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies"
    },
    {
      "id": "recommendation-systems",
      "title": {
        "en": "Algorithms and Technologies for Building Recommendation Systems",
        "uk": "Алгоритми та технології побудови рекомендаційних систем"
      },
      "shortTitle": {
        "en": "Recommendation Systems",
        "uk": "Рекомендаційні системи"
      },
      "description": {
        "en": "A dedicated space for practical projects in recommendation algorithms and personalized information systems.",
        "uk": "Окремий простір для практичних проєктів із рекомендаційних алгоритмів та персоналізованих інформаційних систем."
      },
      "category": {
        "en": "Personalization & discovery",
        "uk": "Персоналізація та рекомендації"
      },
      "icon": "nodes",
      "color": "violet",
      "branchUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems"
    },
    {
      "id": "big-data-processing",
      "title": {
        "en": "Methods and Information Technologies for Big Data Processing",
        "uk": "Методи та інформаційні технології обробки великих даних"
      },
      "shortTitle": {
        "en": "Big Data Processing",
        "uk": "Обробка великих даних"
      },
      "description": {
        "en": "A dedicated space for practical projects in processing, analyzing, and organizing large datasets.",
        "uk": "Окремий простір для практичних проєктів з обробки, аналізу та організації великих наборів даних."
      },
      "category": {
        "en": "Data & computation",
        "uk": "Дані та обчислення"
      },
      "icon": "database",
      "color": "amber",
      "branchUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing"
    }
  ],
  "projects": [
{
  "id": "coursework-car-recommender",
  "features": {
    "uk": [
      "Підбір у чаті",
      "Порівняння авто та експерименти з моделями ціни"
    ],
    "en": [
      "Chat-based catalogue search",
      "Comparison and price model experiments"
    ]
  },
  "title": {
    "uk": "Система рекомендації автомобілів",
    "en": "Car Recommendation System"
  },
  "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/coursework-car-recommender",
  "technologies": [
    "C#",
    "ASP.NET Core",
    "Python"
  ],
  "status": "completed",
  "algorithms": [
    "Ridge",
    "Random Forest",
    "K-means"
  ],
  "number": "КР",
  "description": {
    "uk": "Підбір авто з чатом і поясненням оцінки ціни.",
    "en": "Vehicle recommendations with a chat assistant and explainable price estimates."
  },
  "applicationName": "Car Compass",
  "appPath": "/apps/car-compass/",
  "courseId": "computational-technologies"
},
    {
      "id": "module02-video-content-ranking",
      "number": "M02",
      "courseId": "recommendation-systems",
      "applicationName": "Frame Finder",
      "title": {
        "en": "Video Content Ranking",
        "uk": "Ранжування описів відео"
      },
      "description": {
        "en": "Variant9: genuine BM25, mean Ukrainian FastText and local multilingual ColBERT with query-file uploads.",
        "uk": "Варіант 9: BM25, справжні середні українські FastText та локальний багатомовний ColBERT із завантаженням файлів запиту."
      },
      "assignment": {
        "topic": {
          "en": "Rank video descriptions for a text query",
          "uk": "Ранжування описів відеороликів за текстовим запитом"
        },
        "goal": {
          "en": "Build a C# console application comparing BM25, FastText similarity and simplified local ColBERT; evaluate MAP@10, nDCG@10 and computation time per query.",
          "uk": "Створити консольний застосунок C# для порівняння BM25, FastText similarity та спрощеного локального ColBERT; оцінити MAP@10, nDCG@10 і час на запит."
        },
        "statement": {
          "en": "Preserve the five source descriptions and the original query about explaining neural networks simply. Theory9,19,29,39 under the same ten-step allocation as module01; the handout does not explicitly map theory to variants.",
          "uk": "Зберегти п’ять початкових описів та запит про пояснення основ нейронних мереж простими словами. Теорія 9,19,29,39 за тим самим кроком 10, що й у модулі 01; документ не задає розподіл теорії за варіантами."
        },
        "inputs": {
          "en": "Five unchanged Ukrainian descriptions. Ready genuine FastText300D and ColBERT128D token vectors. Labels are author-declared, Q2–Q5 supplementary. A new query can load a locally prepared compact embedding file.",
          "uk": "П’ять незмінених українських описів. Готові справжні FastText300D та ColBERT128D токенні вектори. Мітки авторські, Q2–Q5 додаткові. Для нового запиту можна завантажити компактний файл справжніх локально підготовлених ембеддингів."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "FastText",
        "ColBERT",
        "ONNX Runtime"
      ],
      "algorithms": [
        "BM25",
        "Mean FastText cosine",
        "ColBERT token MaxSim"
      ],
      "features": {
        "en": [
          "Real300D word vectors and128D pretrained contextual token embeddings.",
          "Console and web share one C# core; new query embedding-file upload.",
          "AP/MAP@10, nDCG@10, measured warm-scoring latency and exact term/token explanations.",
          "Four theory answers, EN/UK and47 numerical checks; no full model weights on Vercel."
        ],
        "uk": [
          "Справжні 300D вектори слів та 128D готові контекстні ембеддинги токенів.",
          "Спільне C#-ядро консолі й сайту; завантаження файла ембеддингів нового запиту.",
          "AP/MAP@10, nDCG@10, виміряний час готового оцінювання та точні внески термів/токенів.",
          "Чотири теоретичні відповіді, EN/UK і 47 чисельних перевірок; без повних ваг моделей на Vercel."
        ]
      },
      "status": "completed",
      "appPath": "/apps/video-content-ranking/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems/module02-video-content-ranking",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/recommendation-systems/module02-video-content-ranking/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/recommendation-systems/reports/module02-video-content-ranking/Recommendation_Module02_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project module02-video-content-ranking/src/VideoRanking.Console -c Release -- compare",
      "launchNote": {
        "en": "Requires .NET SDK10. Console compare/verify or web at http://127.0.0.1:5100/apps/video-content-ranking/. Original data and compact real vectors are included.",
        "uk": "Потрібний .NET SDK10. Консоль compare/verify або веб http://127.0.0.1:5100/apps/video-content-ranking/. Початкові дані та компактні справжні вектори включені."
      },
      "visualKind": "video",
      "modelTitle": {
        "en": "Five descriptions. Three retrieval methods.",
        "uk": "П’ять описів. Три методи пошуку."
      },
      "modelCaption": {
        "en": "Actual lexical, word-vector and neural token scores with transparent relevance judgments.",
        "uk": "Фактичні лексичні, словникові й нейронні токенні оцінки з відкритими мітками релевантності."
      },
      "stats": {
        "dataRows": 5,
        "verificationChecks": 47
      },
      "createdAt": "2026-12-01"
    },
    {
      "id": "05-learning-path-integration",
      "number": "05",
      "courseId": "recommendation-systems",
      "applicationName": "Pathway Studio",
      "title": {
        "en": "Learning Path Model Integration",
        "uk": "Навчання та інтеграція навчальних маршрутів"
      },
      "description": {
        "en": "Continue work01 with a trained C# learning-path recommender, an executed Jupyter Notebook and honest accuracy charts.",
        "uk": "Продовження роботи01: навчена рекомендаційна модель маршрутів C#, виконаний Jupyter Notebook і графіки фактичної точності."
      },
      "assignment": {
        "topic": {
          "en": "Implement and deploy the original project recommender",
          "uk": "Реалізація та розгортання рекомендаційної системи за початковими проєктними даними"
        },
        "goal": {
          "en": "Train an ML recommender from work01 data in Jupyter Notebook, integrate its graphical web app, investigate accuracy and deploy remotely.",
          "uk": "Навчити ML-рекомендаційну систему за даними роботи01 у Jupyter Notebook, інтегрувати графічний вебзастосунок, дослідити точність і виконати віддалене розгортання."
        },
        "statement": {
          "en": "Read the materials, implement the work01 concept with ML in Notebook, provide data processing and graphical results, deploy the app and submit a report with all five answers. No individual variant.",
          "uk": "Ознайомитися з матеріалами, програмно реалізувати концепцію роботи01 з ML у Notebook, забезпечити обробку даних і графічні результати, розгорнути застосунок та оформити звіт із п’ятьма відповідями. Індивідуальних варіантів немає."
        },
        "inputs": {
          "en": "Original synthetic33 ratings,7 profiles,6 C# tracks and13 blocks. C# .NET Interactive Jupyter; ASP.NET Core replaces the Python web framework. Separate19/7/7 train/validation/test, final refit26, no invented real learners.",
          "uk": "Початкові33 модельні оцінки,7 профілів,6 напрямів C# і13 блоків. C# .NET Interactive Jupyter; ASP.NET Core замінює Python-вебфреймворк. Поділ19/7/7 train/validation/test, фінальний refit26, без вигаданих реальних студентів."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "Ridge regression",
        "Jupyter Notebook",
        "Docker"
      ],
      "algorithms": [
        "Content-based ridge regression",
        "Cholesky normal equations",
        "Validation-selected blend"
      ],
      "features": {
        "en": [
          "Executed C# .ipynb:9 cells, actual SVG, exact CLI parity.",
          "37 checks and independent reconstruction of28 held-out predictions.",
          "CSV processing, data matrices, exact additive explanations and original roadmaps.",
          "EN/UK, JSON model export and real deployment in the existing shared container."
        ],
        "uk": [
          "Виконаний C# .ipynb:9 комірок, справжній SVG і точний збіг із CLI.",
          "37 перевірок та незалежний перерахунок28 відкладених прогнозів.",
          "Обробка CSV, матриці, точні пояснення й початкові маршрути.",
          "EN/UK, експорт JSON-моделі та розгортання у наявному контейнері."
        ]
      },
      "status": "completed",
      "appPath": "/apps/learning-paths/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems/05-learning-path-integration",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/recommendation-systems/05-learning-path-integration/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/recommendation-systems/reports/05-learning-path-integration/Recommendation_05_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 05-learning-path-integration/src/Pathway.Web -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK10. Local http://127.0.0.1:5099/apps/learning-paths/. The original compact project data are included.",
        "uk": "Потрібен .NET SDK10. Локально http://127.0.0.1:5099/apps/learning-paths/. Компактні початкові дані включені."
      },
      "visualKind": "pathway",
      "modelTitle": {
        "en": "From the first concept to a trained model",
        "uk": "Від початкової концепції до навченої моделі"
      },
      "modelCaption": {
        "en": "One C# core connects Notebook, accuracy evaluation and the working web interface.",
        "uk": "Спільне C#-ядро поєднує Notebook, перевірку точності та робочий вебінтерфейс."
      },
      "stats": {
        "dataRows": 33,
        "verificationChecks": 37
      },
      "createdAt": "2026-12-01"
    },
    {
      "id": "04-retail-behavior-recommendations",
      "number": "04",
      "courseId": "recommendation-systems",
      "applicationName": "Signal Shelf",
      "title": {
        "en": "Retail Behaviour Recommendations",
        "uk": "Рекомендації за поведінкою покупців"
      },
      "description": {
        "en": "Learn from real Retailrocket events, compare implicit ALS, user cosine and popularity, then simulate a new visit.",
        "uk": "Навчання на реальних подіях Retailrocket, порівняння implicit ALS, user cosine й популярності та симуляція візиту."
      },
      "assignment": {
        "topic": {
          "en": "Behaviour analysis and machine-learning recommendations",
          "uk": "Аналіз поведінки та рекомендації з машинним навчанням"
        },
        "goal": {
          "en": "Verify all32 examples, choose a retail Kaggle dataset, build a working web application and answer all five questions.",
          "uk": "Перевірити всі 32 приклади, обрати retail-датасет Kaggle, створити робочий вебзастосунок і відповісти на всі п’ять питань."
        },
        "statement": {
          "en": "Study and check the supplied examples with screenshots and text, select a retail recommender dataset from Kaggle, integrate it into a web application and prepare the report. There is no individual variant.",
          "uk": "Ознайомитися з матеріалами, перевірити приклади зі скріншотами й текстом, обрати торговельний датасет Kaggle, інтегрувати рекомендаційну систему у вебзастосунок та оформити звіт. Індивідуальних варіантів немає."
        },
        "inputs": {
          "en": "Real Retailrocket v2 events, train-only cohort selection, explicit licence and checksums. Temporal train/validation/test,268 products and25 eligible holdout visitors; a small active-user/popular-item slice. ASP.NET Core is the allowed C# counterpart to Flask/Django.",
          "uk": "Реальні події Retailrocket v2, відбір за train, ліцензія та SHA. Часовий train/validation/test, 268 товарів і 25 придатних тестових відвідувачів; малий зріз активних користувачів і популярних товарів. ASP.NET Core — дозволений C#-аналог Flask/Django."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "Implicit ALS",
        "JavaScript",
        "SVG"
      ],
      "algorithms": [
        "Confidence-weighted ALS",
        "User cosine CF",
        "Distinct-visitor popularity"
      ],
      "features": {
        "en": [
          "14,699 real events packaged in only123KB, with full provenance.",
          "Actual learning and validation tuning; full-catalogue future holdout metrics.",
          "Product IDs, simulated session actions and cold-start handling.",
          "Behaviour segments, sessions, matrix, all32 examples and five answers;44checks."
        ],
        "uk": [
          "14 699 реальних подій лише у 123 КБ з повним походженням.",
          "Справжнє навчання й validation-добір, test-метрики повного каталогу.",
          "Товарні ID, симуляція сесійних дій і холодний старт.",
          "Сегменти, сесії, матриця, всі 32 приклади та п’ять відповідей; 44 перевірки."
        ]
      },
      "status": "completed",
      "appPath": "/apps/retail-behavior/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems/04-retail-behavior-recommendations",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/recommendation-systems/04-retail-behavior-recommendations/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/recommendation-systems/reports/04-retail-behavior-recommendations/Recommendation_04_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 04-retail-behavior-recommendations -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK10. Local http://127.0.0.1:5096/apps/retail-behavior/. The verified123KB slice is included.",
        "uk": "Потрібен .NET SDK 10. Локально http://127.0.0.1:5096/apps/retail-behavior/. Перевірений зріз 123 КБ входить у проєкт."
      },
      "visualKind": "behavior",
      "modelTitle": {
        "en": "From an action to a useful shelf",
        "uk": "Від дії до персональної полиці"
      },
      "modelCaption": {
        "en": "A learned implicit profile, evaluated on separate future events.",
        "uk": "Навчений неявний профіль з оцінюванням на окремих майбутніх подіях."
      },
      "stats": {
        "dataRows": 14699,
        "products": 268,
        "verificationChecks": 44
      },
      "createdAt": "2026-12-01"
    },
    {
      "id": "module02-logistics-routing",
      "number": "M02",
      "courseId": "computational-technologies",
      "applicationName": "Cargo Compass",
      "title": {
        "en": "Logistics Route Optimisation",
        "uk": "Оптимізація логістичних маршрутів"
      },
      "description": {
        "en": "Compare ACO, differential evolution and a fuzzy route evaluator against an exact constrained-routing reference.",
        "uk": "Порівняння ACO, диференційної еволюції та нечіткого оцінювача з точним еталоном маршрутизації."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Module 2 · Logistics routing",
          "uk": "Модуль 2 · Логістична маршрутизація"
        },
        "goal": {
          "en": "Answer questions 9, 24, 39, 54 and implement practical task 9 as a C# console program, with an interactive web view.",
          "uk": "Відповісти на питання 9, 24, 39, 54 та виконати практичну задачу 9 консольною програмою C# із вебінтерфейсом."
        },
        "statement": {
          "en": "A database stores delivery points, warehouse coordinates, distances, cargo quantities and time constraints. Implement ant colony optimisation, differential evolution and a fuzzy route-complexity evaluator respecting delivery priorities. Compare search speed and deviation from minimum transportation costs.",
          "uk": "База даних містить пункти доставки, координати складів, відстані, обсяги вантажу та часові обмеження. Реалізувати мурашиний алгоритм, диференційну еволюцію й нечіткий оцінювач складності маршруту з урахуванням пріоритетів; порівняти швидкість пошуку та точність досягнення мінімальних витрат."
        },
        "inputs": {
          "en": "Actual DuckDB, two fixed vehicles, 4–9 synthetic deliveries, hard capacities and time windows. Exact enumeration supplies a reference; ACO and DE have equal candidate budgets. The supplied Module 2 file has a Module 1 heading inside.",
          "uk": "Справжня DuckDB, два фіксовані автомобілі, 4–9 синтетичних доставок, жорсткі місткості й часові вікна. Повний перебір дає еталон; ACO та DE мають рівні бюджети кандидатів. Наданий файл модуля 2 всередині підписано як модуль 1."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "DuckDB",
        "JavaScript",
        "SVG"
      ],
      "algorithms": [
        "Ant Colony Optimisation",
        "DE/rand/1/bin",
        "Mamdani fuzzy inference",
        "Exact enumeration"
      ],
      "features": {
        "en": [
          "Real SQL tables and downloadable DuckDB database.",
          "Change fleet capacity, traffic, time windows, priorities and search budgets.",
          "Exact optimality gap, repeated-seed summary, route map and delivery schedule.",
          "Mamdani rule activations, honest infeasibility, 43 checks and four theory answers."
        ],
        "uk": [
          "Справжні SQL-таблиці й завантаження бази DuckDB.",
          "Налаштування місткості, трафіку, вікон, пріоритетів та бюджетів пошуку.",
          "Точний розрив від оптимуму, повторні seeds, карта маршрутів і графік доставок.",
          "Активації правил Мамдані, явна недопустимість, 43 перевірки й чотири теоретичні відповіді."
        ]
      },
      "status": "completed",
      "appPath": "/apps/logistics-routing/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/module02-logistics-routing",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/module02-logistics-routing/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/computational-technologies/reports/module02-logistics-routing/Computational_Module_02_Variant_09_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project module02-logistics-routing -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. Local: http://127.0.0.1:5092/apps/logistics-routing/. All optimisation and SQL run in C#.",
        "uk": "Потрібен .NET SDK 10. Локально: http://127.0.0.1:5092/apps/logistics-routing/. Оптимізація та SQL виконуються на C#."
      },
      "visualKind": "logistics",
      "modelTitle": {
        "en": "A dispatch plan you can verify",
        "uk": "План доставок, який можна перевірити"
      },
      "modelCaption": {
        "en": "Two depots, hard limits and a measured gap to the exact minimum.",
        "uk": "Два склади, жорсткі межі та виміряний розрив від точного мінімуму."
      },
      "stats": {
        "warehouses": 2,
        "deliveries": 9,
        "verificationChecks": 43
      },
      "createdAt": "2026-12-01"
    },
    {
      "id": "06-hybrid-market-forecasting",
      "number": "06",
      "courseId": "computational-technologies",
      "applicationName": "Market Weave",
      "title": {
        "en": "Hybrid Financial Market Forecasting",
        "uk": "Гібридне прогнозування фінансових ринків"
      },
      "description": {
        "en": "Combine GA, a neural network and polynomial regression to forecast the next close and evaluate a validation-selected strategy.",
        "uk": "GA, нейромережа та поліноміальна регресія для прогнозу наступного закриття й перевірки стратегії, обраної за validation."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Hybrid computational-intelligence algorithms",
          "uk": "Гібридні алгоритми обчислювального інтелекту"
        },
        "goal": {
          "en": "Reproduce the energy example, implement variant 9 and answer all ten control questions.",
          "uk": "Відтворити енергетичний приклад, виконати варіант 9 і відповісти на всі десять контрольних питань."
        },
        "statement": {
          "en": "Use financial-market CSV data with share prices, trading volumes and market indicators. Predict the next trading day’s price, build an investment strategy and compare the accuracy of three methods. Hybrid: genetic algorithm + neural network + polynomial regression.",
          "uk": "Використати CSV фінансового ринку з цінами акцій, обсягами торгів та індикаторами. Отримати прогноз ціни на найближчий торговий день, стратегію інвестування й порівняння точності трьох методів. Гібрид: генетичний алгоритм + нейронна мережа + поліноміальна регресія."
        },
        "inputs": {
          "en": "The handout permits 10,000–50,000 generated records. The built-in data are explicitly synthetic. Chronological 60/20/20 fit/validation/test, train-only scaling, a frozen holdout, next-open execution and two-sided fees. The threshold optimum is restricted to fixed validation forecasts and the stated long/cash rule.",
          "uk": "Методичка дозволяє 10 000–50 000 згенерованих записів. Вбудовані дані явно синтетичні. Хронологія 60/20/20 train/validation/test, scaler лише за train, незалежний test, виконання на наступному відкритті й дві комісії. Оптимум порога обмежений фіксованими validation-прогнозами та заданим правилом купівлі/готівки."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "JavaScript",
        "SVG"
      ],
      "algorithms": [
        "Genetic Algorithm",
        "Neural MLP / Adam",
        "Polynomial ridge",
        "Fuzzy GA / Neural PSO / Evolution"
      ],
      "features": {
        "en": [
          "Generate, download and import full 10,000–50,000-row market CSV.",
          "Three real forecast models, persistence, price/return metrics and next-session prediction.",
          "Genetic threshold search plus exact validation refinement, fees, drawdown and full equity histories.",
          "Both handout protocols, corrected stored coefficients and a literal random-output diagnostic; 43 checks and ten answers."
        ],
        "uk": [
          "Генерація, завантаження й імпорт повного ринкового CSV на 10 000–50 000 рядків.",
          "Три справжні моделі, persistence, метрики цін/доходностей і прогноз наступної сесії.",
          "GA-пошук порога та точне validation-уточнення, комісії, просідання й повні історії капіталу.",
          "Два протоколи методички, збережені коефіцієнти та діагностика випадкового виходу; 43 перевірки і десять відповідей."
        ]
      },
      "status": "completed",
      "appPath": "/apps/hybrid-market-forecasting/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/06-hybrid-market-forecasting",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/06-hybrid-market-forecasting/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/computational-technologies/reports/06-hybrid-market-forecasting/Report_06_Variant_09_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 06-hybrid-market-forecasting -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. Local: http://127.0.0.1:5088/apps/hybrid-market-forecasting/. Algorithms run in C#; Python is not needed.",
        "uk": "Потрібен .NET SDK 10. Локально: http://127.0.0.1:5088/apps/hybrid-market-forecasting/. Алгоритми працюють на C#; Python не потрібний."
      },
      "visualKind": "market",
      "modelTitle": {
        "en": "Structure, residuals and evolutionary selection",
        "uk": "Структура, залишки та еволюційний добір"
      },
      "modelCaption": {
        "en": "A chronological forecast with explicit trading assumptions.",
        "uk": "Хронологічний прогноз із явними припущеннями стратегії."
      },
      "stats": {
        "dataRows": 10000,
        "forecastMethods": 3,
        "verificationChecks": 43
      },
      "createdAt": "2026-12-01"
    },
    {
      "id": "05-immune-dimensionality",
      "number": "05",
      "courseId": "computational-technologies",
      "applicationName": "Immune Lens",
      "title": {
        "en": "Immune Networks for Dimensionality Reduction",
        "uk": "Імунні мережі для скорочення розмірності"
      },
      "description": {
        "en": "Compare an aiNet–Sammon pipeline with PCA on 13-dimensional Wine data, study parameters and reproduce the immune fraud example.",
        "uk": "Порівняння aiNet–Sammon із PCA на 13-вимірних даних Wine, дослідження параметрів і відтворення імунного прикладу шахрайства."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Artificial immune network models",
          "uk": "Моделі штучних імунних мереж"
        },
        "goal": {
          "en": "Study the theory, reproduce the practical example, implement variant 9 and answer ten control questions.",
          "uk": "Опрацювати теорію, відтворити практичний приклад, виконати варіант 9 і відповісти на десять контрольних питань."
        },
        "statement": {
          "en": "Implement an aiNet model for dimensionality reduction and investigate differences in result quality compared with principal component analysis. The implementation separates aiNet prototype compression from an explicit nonlinear Sammon projection to two dimensions.",
          "uk": "Імплементувати модель aiNet для скорочення розмірності даних та дослідити відмінність у якості результатів порівняно з методом головних компонент. У реалізації стискання прототипів aiNet відокремлено від явної нелінійної проєкції Саммона у два виміри."
        },
        "inputs": {
          "en": "UCI Wine: 178 records and 13 numeric features; fixed 124/54 train/test split. Labels are used only for display. Scaling and model fitting use training data only. Three repeated seeds, nine parameter configurations and a separate literal NSA/CSA/AIN teaching example.",
          "uk": "UCI Wine: 178 записів і 13 числових ознак; фіксований поділ 124/54 train/test. Класи використовуються лише для відображення. Масштабування й навчання — лише за train. Три seed, дев’ять конфігурацій параметрів і окремий буквальний навчальний приклад NSA/CSA/AIN."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "JavaScript",
        "SVG"
      ],
      "algorithms": [
        "aiNet",
        "Sammon mapping",
        "PCA",
        "NSA / CSA / AIN example"
      ],
      "features": {
        "en": [
          "Interactive 13→2 projections, selected samples and actual immune prototypes.",
          "Holdout stress, trustworthiness, neighbour recall, repeated runs and timing.",
          "Nine parameter configurations with SD, real learning histories, JSON / CSV exports.",
          "Both handout scaling protocols, measured ROC and confusion matrices, 36 checks and ten answers."
        ],
        "uk": [
          "Інтерактивні проєкції 13→2, вибір об’єктів і справжні імунні прототипи.",
          "Stress, trustworthiness, повнота сусідів на test, повторні запуски й час.",
          "Дев’ять конфігурацій із SD, фактичні історії навчання, JSON / CSV.",
          "Два протоколи масштабування прикладу, виміряні ROC і матриці, 36 перевірок та десять відповідей."
        ]
      },
      "status": "completed",
      "appPath": "/apps/immune-dimensionality/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/05-immune-dimensionality",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/05-immune-dimensionality/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/computational-technologies/reports/05-immune-dimensionality/Report_05_Variant_09_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 05-immune-dimensionality -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. Local: http://127.0.0.1:5084/apps/immune-dimensionality/. All computations run in C#; Python is not needed.",
        "uk": "Потрібен .NET SDK 10. Локально: http://127.0.0.1:5084/apps/immune-dimensionality/. Усі обчислення виконує C#; Python не потрібний."
      },
      "visualKind": "immune",
      "modelTitle": {
        "en": "From 13 features to a visible structure",
        "uk": "Від 13 ознак до видимої структури"
      },
      "modelCaption": {
        "en": "Immune prototypes, nonlinear mapping and an independent PCA reference.",
        "uk": "Імунні прототипи, нелінійна проєкція та незалежний контроль PCA."
      },
      "stats": {
        "inputDimensions": 13,
        "outputDimensions": 2,
        "verificationChecks": 36
      },
      "createdAt": "2026-11-30"
    },
    {
      "id": "04-robot-path-annealing",
      "number": "04",
      "courseId": "computational-technologies",
      "applicationName": "Anneal Route",
      "title": {
        "en": "Simulated Annealing for Robot Paths",
        "uk": "Імітація відпалу для шляху робота"
      },
      "description": {
        "en": "Plan a safe route in 3D, compare annealing with a genetic algorithm, and investigate search parameters.",
        "uk": "Безпечний шлях у 3D, порівняння імітації відпалу з генетичним алгоритмом і дослідження параметрів пошуку."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Simulated annealing in computational intelligence",
          "uk": "Алгоритм імітації відпалу в обчислювальному інтелекті"
        },
        "goal": {
          "en": "Reproduce the ten-city example, implement variant 9 and answer all ten control questions.",
          "uk": "Відтворити приклад десяти міст, виконати варіант 9 та відповісти на всі десять контрольних питань."
        },
        "statement": {
          "en": "Optimize a robot’s path in a multidimensional environment with fixed obstacles, a defined start and destination, trajectory constraints and obstacle-proximity penalties. Compare route quality, convergence and collisions and study initial temperature, neighbour sampling and agent settings. The handout explicitly permits one earlier comparator, so this project uses GA alongside SA.",
          "uk": "Оптимізувати шлях робота в багатовимірному середовищі з фіксованими перешкодами, початком і фінішем, обмеженнями траєкторій та штрафами за близькість до перешкод. Порівняти якість, збіжність і зіткнення, дослідити початкову температуру, вибірку сусідів і параметри агентів. Методичка прямо дозволяє один попередній алгоритм, тому SA порівнюється з GA."
        },
        "inputs": {
          "en": "3D workspace 20 × 14 × 8; start (1,1,1), goal (19,13,7), three boxes and six interior waypoints. Default: seed 9, 3,000 evaluations × 5 runs per method. Cuboid robot and geometry are explicit modelling assumptions; no dynamics or global continuous optimum is claimed.",
          "uk": "Простір 3D 20 × 14 × 8; початок (1,1,1), фініш (19,13,7), три коробки й шість внутрішніх точок. Початково: seed9, 3000 оцінювань × 5 запусків методу. Кубічний робот і геометрія — явні припущення; фізична динаміка й глобальний неперервний оптимум не заявляються."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "JavaScript",
        "SVG"
      ],
      "algorithms": [
        "Simulated Annealing",
        "Genetic Algorithm",
        "Dijkstra grid reference",
        "Held–Karp TSP"
      ],
      "features": {
        "en": [
          "Whole-segment 3D collision checks with robot-volume expansion.",
          "SA / GA routes, clearance, measured repeated runs and evaluation-based convergence.",
          "15 parameter configurations, three paired seeds per value, CSV / JSON export.",
          "Literal classic/adaptive TSP reproduction, 41 checks and ten control answers."
        ],
        "uk": [
          "Перевірка цілих 3D-відрізків із розширенням перешкод за розміром робота.",
          "Маршрути SA / GA, просвіт, виміряні повтори та збіжність за оцінюваннями.",
          "15 конфігурацій параметрів, три парні seed на значення, CSV / JSON.",
          "Буквальне відтворення класичного/адаптивного TSP, 41 перевірка й десять відповідей."
        ]
      },
      "status": "completed",
      "appPath": "/apps/robot-path-annealing/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/04-robot-path-annealing",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/04-robot-path-annealing/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/computational-technologies/reports/04-robot-path-annealing/Report_04_Variant_09_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 04-robot-path-annealing -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. Local: http://127.0.0.1:5080/apps/robot-path-annealing/. Server computes both algorithms; no Python runtime is needed.",
        "uk": "Потрібен .NET SDK 10. Локально: http://127.0.0.1:5080/apps/robot-path-annealing/. Обидва алгоритми обчислює сервер; Python не потрібний."
      },
      "visualKind": "annealing",
      "modelTitle": {
        "en": "Safe paths through 3D obstacles",
        "uk": "Безпечні шляхи серед 3D-перешкод"
      },
      "modelCaption": {
        "en": "Temperature, geometry and measured search dynamics.",
        "uk": "Температура, геометрія та виміряна динаміка пошуку."
      },
      "stats": {
        "dimensions": 3,
        "searchMethods": 2,
        "verificationChecks": 41
      },
      "createdAt": "2026-11-30"
    },
    {
      "id": "module-02-store-rating-analytics",
      "number": "M02",
      "courseId": "big-data-processing",
      "applicationName": "Rating Scope",
      "title": {
        "en": "Store Rating MapReduce and OLAP",
        "uk": "MapReduce та OLAP рейтингів магазинів"
      },
      "description": {
        "en": "Generate 10,000–50,000 product ratings, compute store averages through MapReduce, and explore a SQL-verified OLAP cube.",
        "uk": "Генерація 10 000–50 000 оцінок товарів, обчислення середніх магазинів через MapReduce та OLAP-куб зі звіркою SQL."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Module 02: Big Data theory, MapReduce and OLAP",
          "uk": "Модуль 02: теорія великих даних, MapReduce та OLAP"
        },
        "goal": {
          "en": "Answer questions 9, 24, 39 and 54, implement variant 9 on a generated dataset of 10,000–50,000 records and integrate OLAP grouping.",
          "uk": "Відповісти на питання 9, 24, 39 і 54, виконати варіант 9 на згенерованому наборі 10 000–50 000 записів та додати OLAP-групування."
        },
        "statement": {
          "en": "Aggregate product ratings across stores and output each store’s average. Input: store_id, product_id, rating. The handout example gives ST01=4 and ST02=4. Instructor-approved C#/.NET replaces Python/mrjob/PySpark; explicit local map, combiner, shuffle and reduce stages preserve sums and counts. OLAP uses the supplied store/product dimensions. The 60 theory questions are allocated cyclically across 15 variants, following the previous modules.",
          "uk": "Агрегувати рейтинги товарів за магазинами та вивести середнє. Вхід: store_id, product_id, rating. Приклад методички дає ST01=4 і ST02=4. Погоджений C#/.NET замінює Python/mrjob/PySpark; явні локальні map, combiner, shuffle та reduce зберігають суми й кількості. OLAP використовує наявні виміри магазину й товару. 60 теоретичних питань розподілено циклічно між 15 варіантами за попереднім принципом."
        },
        "inputs": {
          "en": "Default: 20,000 synthetic observations, seed 9, 12 stores, 40 products. Supported: 10,000–50,000 valid records, 1–16 mapper/reducer partitions, store/product filters and CSV upload. The 1–5 scale is a documented assumption. Identical rows count separately.",
          "uk": "Початково: 20 000 синтетичних спостережень, seed9, 12 магазинів, 40 товарів. Підтримано 10 000–50 000 коректних рядків, 1–16 партицій mapper/reducer, фільтри магазину/товару та CSV. Шкала 1–5 — явне припущення. Однакові рядки враховуються окремо."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "Parallel.For",
        "DuckDB SQL",
        "SVG"
      ],
      "algorithms": [
        "Local MapReduce",
        "Stable hash shuffle",
        "Weighted roll-up",
        "SQL CUBE reconciliation"
      ],
      "features": {
        "en": [
          "Actual generated dataset and full CSV download.",
          "Map, combiner, shuffle and reduce traces with observed partition counts.",
          "Store/product OLAP levels, heatmap, slice/dice and null empty-slice mean.",
          "Four SQL reconciliations, 31 checks, EN/UK, four theory answers and results ZIP."
        ],
        "uk": [
          "Справжній згенерований набір і повний CSV для завантаження.",
          "Протокол map, combiner, shuffle та reduce з фактичними кількостями партицій.",
          "Рівні OLAP магазину/товару, матриця, slice/dice та null середній порожнього зрізу.",
          "Чотири SQL-звірки, 31 перевірка, EN/UK, чотири теоретичні відповіді та ZIP."
        ]
      },
      "status": "completed",
      "appPath": "/apps/store-rating-analytics/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/module-02-store-rating-analytics",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/module-02-store-rating-analytics/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/big-data-processing/reports/module-02-store-rating-analytics/Big_Data_Module_02_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project module-02-store-rating-analytics -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. Local: http://127.0.0.1:5076/apps/store-rating-analytics/. DuckDB is restored through NuGet. This is local parallel processing, not a Spark/Hadoop cluster.",
        "uk": "Потрібен .NET SDK 10. Локально: http://127.0.0.1:5076/apps/store-rating-analytics/. DuckDB відновлюється через NuGet. Виконання локальне паралельне; кластера Spark/Hadoop немає."
      },
      "visualKind": "ratings",
      "modelTitle": {
        "en": "One rating. Every dimension.",
        "uk": "Кожна оцінка. Усі виміри."
      },
      "modelCaption": {
        "en": "MapReduce → sum/count → OLAP → independent SQL.",
        "uk": "MapReduce → sum/count → OLAP → незалежний SQL."
      },
      "stats": {
        "generatedRecords": 20000,
        "olapLevels": 4,
        "verificationChecks": 31
      },
      "createdAt": "2026-11-30"
    },
    {
      "id": "06-trade-visual-analytics",
      "number": "06",
      "courseId": "big-data-processing",
      "applicationName": "Trade Atlas",
      "title": {
        "en": "Visual Analysis of International Trade",
        "uk": "Візуальний аналіз міжнародної торгівлі"
      },
      "description": {
        "en": "Real World Bank indicators and bilateral WITS exports: country comparison, Sankey flows and a Sunburst hierarchy.",
        "uk": "Справжні показники World Bank і двосторонній експорт WITS: порівняння країн, потоки Sankey та ієрархія Sunburst."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Core aspects of visual big data analysis",
          "uk": "Основні аспекти візуального аналізу великих даних"
        },
        "goal": {
          "en": "Analyze international trade using an open dataset of more than 10,000 records, three visualizations, economic-group filters and PNG exports.",
          "uk": "Дослідити міжнародну торгівлю на відкритому наборі понад 10 000 записів, побудувати три візуалізації, фільтри економічних груп та експорт PNG."
        },
        "statement": {
          "en": "Variant 9: compare countries using Trade as percentage of GDP; build a Sankey diagram of merchandise flows according to available data and a Sunburst hierarchy from regions to trade types. Filter by selected economic groups and export each chart as PNG. Data processing is implemented in instructor-approved C#/.NET; interactive D3.js visualizations are retained.",
          "uk": "Варіант 9: проаналізувати міжнародну торгівлю за Trade as percentage of GDP; виконати граф порівняння країн, Sankey товарних потоків відповідно до доступних даних та Sunburst від регіонів до типів торгівлі. Забезпечити фільтрацію вибраних економічних груп і експорт кожної діаграми в PNG. Обробку виконано на погодженому C#/.NET, інтерактивну D3.js-візуалізацію збережено."
        },
        "inputs": {
          "en": "11,818 actual WDI country–year records (31,688 non-null values), 2,933 real bilateral WITS flows, a shared 2023 analysis slice. WITS covers 17 of 20 requested exporters; three unavailable reporters are documented. Income groups classify the snapshot date, not historical membership.",
          "uk": "11 818 справжніх записів країна–рік WDI (31 688 непорожніх значень), 2 933 двосторонні потоки WITS; спільний зріз за 2023 рік. WITS охоплює 17 із 20 запитаних експортерів; три відсутні позначені. Групи доходів відповідають даті знімка, а не історичному складу."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "D3.js",
        "d3-sankey",
        "World Bank WDI",
        "WITS"
      ],
      "algorithms": [
        "Income-group filtering",
        "Conservative flow aggregation",
        "Radial partition",
        "SVG-to-PNG export"
      ],
      "features": {
        "en": [
          "Country comparison by goods-and-services trade / GDP, with values over 100% preserved.",
          "Real reporter-to-partner merchandise exports, grouped without losing observed weights.",
          "Region → economy → exports/imports Sunburst with interactive drill-down.",
          "EN/UK, economic-group filters, source provenance, data tables, 25 checks and three PNG exports."
        ],
        "uk": [
          "Порівняння торгівлі товарами й послугами / ВВП зі збереженням значень понад 100%.",
          "Справжні товарні потоки експортер→партнер зі збереженням суми ваг після групування.",
          "Sunburst регіон → економіка → експорт/імпорт з інтерактивною деталізацією.",
          "EN/UK, фільтри доходів, походження даних, таблиці, 25 перевірок та три PNG-експорти."
        ]
      },
      "status": "completed",
      "appPath": "/apps/trade-visual-analytics/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/06-trade-visual-analytics",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/06-trade-visual-analytics/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/big-data-processing/reports/06-trade-visual-analytics/Big_Data_06_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 06-trade-visual-analytics -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. The real snapshot is included; no external API access is needed at runtime. Local: http://127.0.0.1:5072/apps/trade-visual-analytics/.",
        "uk": "Потрібен .NET SDK 10. Справжній знімок даних включений; мережевий доступ до API при звичайній роботі не потрібен. Локально: http://127.0.0.1:5072/apps/trade-visual-analytics/."
      },
      "visualKind": "trade",
      "modelTitle": {
        "en": "Trade, in perspective.",
        "uk": "Торгівля в деталях."
      },
      "modelCaption": {
        "en": "Compare economies. Follow actual flows. Explore the hierarchy.",
        "uk": "Порівняй економіки. Простеж реальні потоки. Досліди ієрархію."
      },
      "stats": {
        "countryYearRecords": 11818,
        "bilateralFlows": 2933,
        "visualizations": 3
      },
      "createdAt": "2026-11-30"
    },
    {
      "id": "05-cluster-coordination",
      "number": "05",
      "courseId": "big-data-processing",
      "applicationName": "Cluster Pulse",
      "title": {
        "en": "Cluster Coordination with ZooKeeper",
        "uk": "Координація кластера через ZooKeeper"
      },
      "description": {
        "en": "Five separate C# worker processes, a real ZooKeeper registry, sequential task queue, leader election and partial-failure recovery.",
        "uk": "П’ять окремих C#-процесів, справжній реєстр ZooKeeper, послідовна черга задач, вибори лідера та відновлення після часткової відмови."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Managing a cluster of computing nodes with Apache ZooKeeper",
          "uk": "Особливості керування кластером обчислювальних вузлів з використанням Apache ZooKeeper"
        },
        "goal": {
          "en": "Register workers, produce at least ten tasks, observe failure and asynchronous recovery, and display live membership and queue length.",
          "uk": "Зареєструвати worker, створити щонайменше десять задач, дослідити відмову й асинхронне відновлення та показати поточний склад і довжину черги."
        },
        "statement": {
          "en": "Variant 9: start five workers, stop two and restart only one. The actions imply 5 → 3 → 4 active workers; the handout’s 5 → 4 → 5 figures are an arithmetic error. Replace Python/Kazoo with instructor-approved C#/.NET and ZooKeeperNetEx, retaining a real Apache ZooKeeper server. The implemented persistent queue retains interrupted tasks until an atomic result commit.",
          "uk": "Варіант 9: запустити п’ять worker, зупинити два й повернути лише один. Із цих дій випливає 5 → 3 → 4 активних вузлів; числа 5 → 4 → 5 у методичці є арифметичною помилкою. За дозволом викладача Python/Kazoo замінено на C#/.NET і ZooKeeperNetEx, але сервер Apache ZooKeeper справжній. Постійна черга зберігає перервані задачі до атомарного підтвердження результату."
        },
        "inputs": {
          "en": "10–40 tasks, 200–1500 ms base duration, and restart worker-1 or worker-2. Each run uses an isolated local server and five separate OS processes.",
          "uk": "10–40 задач, базова тривалість 200–1500 мс та повернення worker-1 або worker-2. Кожен запуск використовує ізольований локальний сервер і п’ять окремих процесів ОС."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "Apache ZooKeeper",
        "ZooKeeperNetEx",
        "JavaScript"
      ],
      "algorithms": [
        "Ephemeral service registry",
        "Sequential task queue",
        "Predecessor-watch leader election",
        "Version-fenced atomic commit"
      ],
      "features": {
        "en": [
          "Real worker PIDs, TCP sessions and session-owned ephemeral registrations.",
          "Variant 9 membership 5 → 3 → 4, leader failover and retry of interrupted tasks.",
          "Live event stream, znode tree, task results, twenty checks and JSON/CSV/ZIP exports.",
          "English/Ukrainian interface, assignment, protocol and ten control questions."
        ],
        "uk": [
          "Справжні PID worker, TCP-сесії та ephemeral-реєстрації, що належать сесіям.",
          "Склад 5 → 3 → 4, зміна лідера й повторне виконання перерваних задач.",
          "Живий журнал, дерево znode, результати, двадцять перевірок та експорт JSON/CSV/ZIP.",
          "Інтерфейс EN/UK, умова, протокол і десять контрольних питань."
        ]
      },
      "status": "completed",
      "appPath": "/apps/cluster-coordination/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/05-cluster-coordination",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/05-cluster-coordination/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/big-data-processing/reports/05-cluster-coordination/Big_Data_05_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 05-cluster-coordination -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10, Java 21 and Apache ZooKeeper 3.9.7. Set JAVA_HOME and ZOOKEEPER_HOME. Local address: http://127.0.0.1:5070/apps/cluster-coordination/.",
        "uk": "Потрібні .NET SDK 10, Java 21 та Apache ZooKeeper 3.9.7. Задайте JAVA_HOME і ZOOKEEPER_HOME. Локальна адреса: http://127.0.0.1:5070/apps/cluster-coordination/."
      },
      "visualKind": "coordination",
      "modelTitle": {
        "en": "A cluster that recovers.",
        "uk": "Кластер, що відновлюється."
      },
      "modelCaption": {
        "en": "Five workers → two failures → one restart. A real ZooKeeper experiment.",
        "uk": "П’ять worker → дві відмови → один перезапуск. Справжній експеримент ZooKeeper."
      },
      "stats": {
        "workerProcesses": 5,
        "minimumTasks": 10,
        "liveChecks": 20
      },
      "createdAt": "2026-11-30"
    },
    {
      "id": "04-retail-category-analytics",
      "number": "04",
      "courseId": "big-data-processing",
      "applicationName": "Retail Lens",
      "title": {
        "en": "Retail Category Analytics",
        "uk": "Агрегація продажів за категоріями"
      },
      "description": {
        "en": "A retail analytics pipeline in C#: clean CSV and catalog JSON, write date-partitioned Parquet, join products, aggregate categories and verify daily replacement.",
        "uk": "Роздрібний C#-конвеєр: очищення CSV та JSON-каталогу, денні Parquet-партиції, JOIN товарів, статистика категорій і перевірка заміни дня."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Aggregation of large data with Hive",
          "uk": "Агрегація великих даних на базі Hive"
        },
        "goal": {
          "en": "Reproduce the retail example and implement category statistics through a product-catalog JOIN.",
          "uk": "Виконати приклад роздрібної аналітики та отримати статистику категорій через об’єднання з каталогом товарів."
        },
        "statement": {
          "en": "Add a product catalog table (product_id, category, name). Join sales and the catalog to obtain sales statistics by category. Also reproduce and document the general retail pipeline. The teacher permits C#/.NET technology equivalents: DuckDB SQL and real Parquet/ZSTD are used on one node; Apache Hive and HDFS are not running.",
          "uk": "Додати у Hive таблицю з каталогом товарів (product_id, category, name). Реалізувати запит з об’єднанням таблиць продажів і каталогу для отримання статистики продажів за категоріями. Також виконати й задокументувати загальний приклад роздрібної аналітики. За дозволом викладача використано аналоги на C#/.NET: DuckDB SQL і справжній Parquet/ZSTD на одному вузлі; Hive та HDFS не запускаються."
        },
        "inputs": {
          "en": "CSV transactions and a JSON product catalog; reproducible seed-9 example or uploaded files. Date/store filters and optional complete daily replacement snapshots.",
          "uk": "CSV-транзакції та JSON-каталог; відтворюваний приклад seed 9 або власні файли. Фільтри дат і магазину та необов’язковий повний знімок оновлення дня."
        }
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "DuckDB SQL",
        "Parquet/ZSTD",
        "JavaScript"
      ],
      "algorithms": [
        "SQL JOIN + GROUP BY",
        "COUNT DISTINCT",
        "Window aggregation",
        "Idempotent partition replacement"
      ],
      "features": {
        "en": [
          "Category revenue, units, distinct receipts and customers through a real SQL JOIN.",
          "Daily/store/product totals, top products and a seven-row moving average.",
          "Data cleaning, complete daily replacement, four reconciliation checks and 29 automated tests.",
          "English/Ukrainian interface, source uploads and CSV/Parquet/JSON/SQL download."
        ],
        "uk": [
          "Виручка, одиниці, унікальні чеки й покупці категорій через справжній SQL JOIN.",
          "Денні підсумки магазинів і товарів, топ товарів та ковзне середнє за сімома рядками.",
          "Очищення, заміна денного знімка, чотири звірки й 29 автоматичних перевірок.",
          "Інтерфейс EN/UK, власні джерела й завантаження CSV, Parquet, JSON та SQL."
        ]
      },
      "status": "completed",
      "appPath": "/apps/retail-category-analytics/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/04-retail-category-analytics",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/04-retail-category-analytics/IMPLEMENTATION.md",
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/big-data-processing/reports/04-retail-category-analytics/Big_Data_04_Kosmachevskyi.docx",
      "runCommand": "dotnet run --project 04-retail-category-analytics -c Release -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. The standalone app opens at http://127.0.0.1:5068/apps/retail-category-analytics/.",
        "uk": "Потрібен .NET SDK 10. Самостійний застосунок відкривається за адресою http://127.0.0.1:5068/apps/retail-category-analytics/."
      },
      "visualKind": "retail",
      "modelTitle": {
        "en": "Sales meet their categories.",
        "uk": "Продажі та їхні категорії."
      },
      "stats": {
        "categories": 4,
        "stores": 3,
        "datePartitions": 30
      },
      "createdAt": "2026-11-30"
    },
    {
      "id": "module-01-iot-sensor-analytics",
      "number": "M1",
      "courseId": "big-data-processing",
      "applicationName": "Sensor Scope",
      "title": {
        "en": "IoT Sensor Analytics",
        "uk": "Аналіз IoT-сенсорів"
      },
      "description": {
        "en": "Clean telemetry, average UTC intervals, measure Pearson correlation, identify persistent breaches and explore a C# MapReduce example.",
        "uk": "Очищення телеметрії, середні за інтервалами UTC, кореляція Пірсона, систематичні перевищення та приклад MapReduce на C#."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "IoT sensor measurements and big-data analytics",
          "uk": "Обробка сенсорних вимірювань та аналітика великих даних"
        },
        "goal": {
          "en": "Complete theory questions 9, 24, 39 and 54 and implement IoT variant 9.",
          "uk": "Виконати теоретичні питання 9, 24, 39, 54 і практичний варіант 9 про IoT-сенсори."
        },
        "statement": {
          "en": "Create sensor_id, temperature, humidity, pressure and timestamp data. Clean erroneous measurements, average time intervals, calculate temperature–humidity correlation, identify systematically out-of-bound sensors and save the results as Parquet. The teacher permits C#/.NET equivalents. DuckDB SQL is used on one node; Spark and Hadoop are not executed.",
          "uk": "Створити набір даних із полями sensor_id, temperature, humidity, pressure, timestamp. Очистити помилкові вимірювання, усереднити значення за часовими інтервалами, обчислити кореляцію температури й вологості, визначити сенсори із систематичними перевищеннями та зберегти результати в Parquet. За дозволом викладача використано C#/.NET і DuckDB SQL на одному вузлі; Spark та Hadoop не запускаються."
        },
        "inputs": {
          "en": "Synthetic seed-9 CSV or an uploaded file; °C, %, hPa and explicit UTC timestamps. Configure windows, operating bounds, minimum readings and persistent-breach criteria.",
          "uk": "Синтетичний CSV seed=9 або власний файл; °C, %, hPa та часові позначки з явним зміщенням UTC. Налаштуйте інтервали, робочі межі, мінімум вимірювань і критерій систематичності."
        },
        "theory": [
          {
            "number": 9,
            "question": {
              "en": "Clustering software for big data",
              "uk": "Програмні продукти кластерного аналізу великих даних"
            }
          },
          {
            "number": 24,
            "question": {
              "en": "Practical big-data analytics methods",
              "uk": "Практичні методи аналітики великих даних"
            }
          },
          {
            "number": 39,
            "question": {
              "en": "Advanced analytics methods",
              "uk": "Складні методи аналітики великих обсягів даних"
            }
          },
          {
            "number": 54,
            "question": {
              "en": "MapReduce and word-frequency counting",
              "uk": "MapReduce та підрахунок частоти слів"
            }
          }
        ]
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "DuckDB SQL",
        "Parquet",
        "Parallel.For",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "Time-window aggregation",
        "Pearson correlation",
        "Threshold analysis",
        "MapReduce"
      ],
      "state": "online",
      "appPath": "/apps/iot-sensor-analytics/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/module-01-iot-sensor-analytics",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/module-01-iot-sensor-analytics/IMPLEMENTATION.md",
      "runCommand": "cd module-01-iot-sensor-analytics\ndotnet run -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. Open http://localhost:5067/apps/iot-sensor-analytics/.",
        "uk": "Потрібен .NET SDK 10. Відкрийте http://localhost:5067/apps/iot-sensor-analytics/."
      },
      "visualKind": "sensors",
      "stats": {},
      "modelTitle": {
        "en": "Readings, intervals and sensor health.",
        "uk": "Вимірювання, інтервали та стан сенсорів."
      },
      "modelCaption": {
        "en": "C# validation, SQL analytics and full Parquet outputs, with an independent MapReduce demonstration.",
        "uk": "Перевірка C#, SQL-аналітика та повні результати Parquet з окремим прикладом MapReduce."
      },
      "features": {
        "en": [
          "Analyze synthetic or uploaded sensor CSV.",
          "Keep operational breaches while removing erroneous values.",
          "Inspect UTC interval means, Pearson r and systematic-breach rules.",
          "Download three actual Parquet tables and run word-frequency MapReduce."
        ],
        "uk": [
          "Аналізуйте синтетичний або власний CSV сенсорів.",
          "Зберігайте робочі перевищення й відхиляйте помилкові значення.",
          "Досліджуйте часові середні UTC, Pearson r і правило систематичності.",
          "Завантажуйте три справжні Parquet-таблиці та виконуйте MapReduce для слів."
        ]
      }
    },
    {
      "id": "03-loan-portfolio-etl",
      "number": "03",
      "courseId": "big-data-processing",
      "applicationName": "Portfolio Flow",
      "title": {
        "en": "Consumer Loan ETL",
        "uk": "ETL аналіз споживчих кредитів"
      },
      "description": {
        "en": "Turn five JSON sources into a clean credit portfolio, inspect overdue debt and risk, and query a genuine Parquet summary.",
        "uk": "Перетворюйте п’ять JSON-джерел на кредитний портфель, аналізуйте прострочення й ризик та виконуйте запити до справжнього Parquet."
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Apache Spark for ETL tasks",
          "uk": "Застосування Apache Spark для вирішення завдань ETL"
        },
        "goal": {
          "en": "Build a reproducible ETL pipeline for consumer loan analytics.",
          "uk": "Побудувати відтворюваний ETL-конвеєр для аналізу споживчих кредитів."
        },
        "statement": {
          "en": "Build clients, loans, payments, credit_history and regions tables. Load JSON, clean missing solvency values, compute average loan term, overdue amount and risk rating. Save loan_portfolio_summary in Parquet optimized for OLAP. The teacher permits C#/.NET equivalents: this implementation uses DuckDB SQL on one node.",
          "uk": "Варіант 9. Побудувати базу з таблицями clients, loans, payments, credit_history, regions. Здійснити завантаження даних з JSON-файлів, очистити пропущені значення щодо платоспроможності клієнтів. У процесі трансформації обчислити середній термін кредиту, суму прострочених платежів і рейтинг ризику. Зберегти результат у таблицю loan_portfolio_summary, оптимізувавши її у форматі Parquet для швидких OLAP-запитів. За дозволом викладача використано C#/.NET та DuckDB SQL — аналог на одному вузлі."
        },
        "inputs": {
          "en": "Five JSON arrays. A deterministic synthetic seed-9 dataset is included; users can upload their own files. Amounts are UAH. Risk is an educational heuristic, not a trained lending model. Spark/PostgreSQL are not executed.",
          "uk": "П’ять JSON-масивів. Доступний синтетичний приклад seed=9 і завантаження власних файлів. Суми у гривнях. Ризик — навчальна евристика, а не навчена кредитна модель. Apache Spark і PostgreSQL не запускаються."
        },
        "theory": []
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "DuckDB SQL",
        "Parquet",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "ETL",
        "Median imputation",
        "SQL joins",
        "Risk scoring",
        "OLAP"
      ],
      "state": "online",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/03-loan-portfolio-etl",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/03-loan-portfolio-etl/IMPLEMENTATION.md",
      "runCommand": "cd 03-loan-portfolio-etl\ndotnet run -- serve",
      "launchNote": {
        "en": "Requires .NET SDK 10. Open http://localhost:5065/apps/loan-portfolio-etl/. Demo data is generated in C#.",
        "uk": "Потрібен .NET SDK 10. Відкрийте http://localhost:5065/apps/loan-portfolio-etl/. Приклад генерується на C#."
      },
      "visualKind": "portfolio",
      "stats": {},
      "modelTitle": {
        "en": "Five sources. One clear portfolio.",
        "uk": "П’ять джерел та зрозумілий портфель."
      },
      "modelCaption": {
        "en": "JSON validation, relational SQL transforms and a compressed Parquet summary.",
        "uk": "Перевірка JSON, реляційні SQL-перетворення та стиснений підсумок Parquet."
      },
      "features": {
        "en": [
          "Run the complete JSON → SQL → Parquet pipeline.",
          "Inspect imputed values, rejected rows and source SHA-256 hashes.",
          "Explore per-region summaries and individual loan risk.",
          "Query Parquet with SQL and download the full database and result ZIP."
        ],
        "uk": [
          "Виконуйте повний конвеєр JSON → SQL → Parquet.",
          "Перевіряйте імпутацію, відхилені рядки та SHA-256 джерел.",
          "Аналізуйте регіональний підсумок і ризик окремих кредитів.",
          "Виконуйте SQL до Parquet та зберігайте базу й повний ZIP."
        ]
      },
      "status": "completed",
      "verificationChecks": 12,
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/big-data-processing/reports/03-loan-portfolio-etl/Big_Data_03_Kosmachevskyi.docx",
      "verificationUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/reports/03-loan-portfolio-etl/verification.json",
      "appPath": "/apps/loan-portfolio-etl/"
    },
    {
      "id": "02-movie-interest-neighbors",
      "number": "02",
      "courseId": "big-data-processing",
      "applicationName": "Interest Atlas",
      "title": {
        "en": "Movie Interest Neighbors",
        "uk": "Спільні інтереси користувачів MovieLens"
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Apache Spark and the MapReduce model",
          "uk": "Робота з Apache Spark та моделлю MapReduce"
        },
        "goal": {
          "en": "Explore MapReduce and data-parallel processing by finding users with common movie interests.",
          "uk": "Дослідити MapReduce та паралельну обробку даних на задачі пошуку користувачів зі спільними вподобаннями."
        },
        "statement": {
          "en": "Variant 9: use MovieLens 100K to find users with common interests. Form top-K neighborhoods using liked-movie sets and Jaccard similarity. Implement inverted movie-user pair aggregation and a self-join approach. Study sensitivity to rating and minimum-common-movie thresholds, and compare execution times for different partition counts. The teacher permits a custom stack: this implementation uses C# MapReduce and PLINQ as a local analogue of Spark.",
          "uk": "Варіант 9 — виявлення спільних інтересів користувачів через аналіз співпереглядів на основі рейтингових даних MovieLens 100K. Сформувати топ-K сусідів за множинами вподобаних фільмів та коефіцієнтом Жаккара; виконати інвертування пар фільм–користувач, підрахунок перетинів і нормування, а також self-join з агрегацією. Дослідити вплив порогу рейтингу, мінімальної кількості спільних фільмів та числа партицій. За дозволом викладача реалізацію виконано на C#: явний MapReduce і PLINQ як локальний аналог Spark."
        },
        "inputs": {
          "en": "Official MovieLens 100K: 100,000 ratings, 943 users and 1,682 movies, verified by SHA-256. A liked movie has rating ≥ r. Choose user, r, minimum common movies, K and logical partition count. Both independent engines must agree on all pair intersections and all top-K lists. Structural coverage and neighborhood stability do not measure held-out prediction accuracy.",
          "uk": "Офіційний MovieLens 100K: 100 000 оцінок, 943 користувачі та 1 682 фільми з перевіркою SHA-256. Уподобаний фільм має оцінку ≥ r. Задайте користувача, r, мінімальний перетин, K та число логічних партицій. Дві незалежні реалізації повинні збігатися для всіх перетинів і списків топ-K. Покриття та стійкість списків не є точністю прогнозу на відкладених даних."
        },
        "theory": [
          {
            "number": 1,
            "question": {
              "en": "How do shuffle and wide transformations differ?",
              "uk": "У чому полягає концептуальна різниця між операціями shuffle у MapReduce та wide transformations у Spark і чому неправильне управління цими етапами призводить до деградації продуктивності"
            }
          },
          {
            "number": 2,
            "question": {
              "en": "How does lineage support recovery?",
              "uk": "Як Spark забезпечує відновлення обчислень при збоях на відміну від Hadoop MapReduce та яку роль у цьому відіграє lineage"
            }
          },
          {
            "number": 3,
            "question": {
              "en": "Why prefer reduceByKey to groupByKey for aggregation?",
              "uk": "Чому використання groupByKey у Spark вважається небажаним у більшості сценаріїв на користь reduceByKey і які саме витрати пам’яті за цим стоять"
            }
          },
          {
            "number": 4,
            "question": {
              "en": "How do persist and cache differ?",
              "uk": "Чим відрізняється persist від cache у Spark і як вибір рівня збереження (memory only чи memory and disk) впливає на продуктивність повторних обчислень"
            }
          },
          {
            "number": 5,
            "question": {
              "en": "Why is Spark useful for iterative algorithms?",
              "uk": "Чому MapReduce складно адаптувати для ітеративних алгоритмів машинного навчання на кшталт PageRank або k-means та як Spark вирішує цю проблему"
            }
          },
          {
            "number": 6,
            "question": {
              "en": "What are the driver and executors responsible for?",
              "uk": "У чому полягає різниця між драйвер процесом та екзек’юторами у Spark і що станеться, якщо драйвер перевантажений або завершується помилкою"
            }
          },
          {
            "number": 7,
            "question": {
              "en": "How does Catalyst optimize SQL queries?",
              "uk": "Як Spark SQL виконує оптимізацію запитів за допомогою Catalyst Optimizer і чим такий підхід відрізняється від класичного rule-based оптимізатора у MapReduce Hive"
            }
          },
          {
            "number": 8,
            "question": {
              "en": "When should broadcast variables and joins be used?",
              "uk": "У яких сценаріях використання Broadcast змінних у Spark справді виправдане та що станеться, якщо замінити broadcast join на стандартний shuffle join"
            }
          },
          {
            "number": 9,
            "question": {
              "en": "How do RDD and DataFrame fault tolerance relate?",
              "uk": "Чим відрізняється fault tolerance у RDD і DataFrame та як Spark приймає рішення які саме дані тримати в пам’яті а які реконструювати"
            }
          },
          {
            "number": 10,
            "question": {
              "en": "When can MapReduce be a better fit?",
              "uk": "Поясни ситуацію коли MapReduce може виявитись виграшнішим за Spark попри загальне визнання переваг Spark і наведи реальний або гіпотетичний сценарій"
            }
          }
        ]
      },
      "description": {
        "en": "Explore Jaccard neighborhoods, inspect shared movies, compare C# MapReduce with PLINQ and run threshold and partition experiments.",
        "uk": "Досліджуйте сусідів за Жаккаром, переглядайте спільні фільми, порівнюйте C# MapReduce з PLINQ та запускайте експерименти з порогами й партиціями."
      },
      "technologies": [
        "C#",
        ".NET 10",
        "ASP.NET Core",
        "PLINQ",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "MapReduce",
        "Self-join",
        "Jaccard similarity",
        "Top-K"
      ],
      "state": "online",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/02-movie-interest-neighbors",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/02-movie-interest-neighbors/IMPLEMENTATION.md",
      "runCommand": "cd 02-movie-interest-neighbors\ndotnet run -- prepare --data ./data\ndotnet run -- serve --data ./data",
      "launchNote": {
        "en": "Requires .NET SDK 10. The prepare command downloads and verifies official MovieLens 100K. Open http://localhost:5064/apps/movie-interest-neighbors/.",
        "uk": "Потрібен .NET SDK 10. Команда prepare завантажує й перевіряє офіційний MovieLens 100K. Відкрийте http://localhost:5064/apps/movie-interest-neighbors/."
      },
      "visualKind": "interests",
      "stats": {},
      "modelTitle": {
        "en": "Shared movies. Closer interests.",
        "uk": "Спільні фільми та інтереси."
      },
      "modelCaption": {
        "en": "An illustration of a user neighborhood. Actual Jaccard scores and top-K lists are computed in the application.",
        "uk": "Ілюстрація сусідства користувача. Фактичні коефіцієнти Жаккара й топ-K обчислюються в застосунку."
      },
      "features": {
        "en": [
          "Choose thresholds and form top-K lists for all users.",
          "Inspect actual shared movies and export CSV or JSON.",
          "Compare nine threshold settings and four partition counts.",
          "Read the assignment, .NET implementation scope and ten Spark answers."
        ],
        "uk": [
          "Налаштовуйте пороги й формуйте топ-K для всіх користувачів.",
          "Переглядайте спільні фільми та експортуйте CSV чи JSON.",
          "Порівнюйте дев’ять комбінацій порогів і чотири кількості партицій.",
          "Читайте умову, межі реалізації на .NET та десять відповідей про Spark."
        ]
      },
      "status": "completed",
      "verificationChecks": 10,
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/big-data-processing/reports/02-movie-interest-neighbors/Big_Data_02_Kosmachevskyi.docx",
      "verificationUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/reports/02-movie-interest-neighbors/verification.json",
      "appPath": "/apps/movie-interest-neighbors/"
    },
    {
      "id": "01-hdfs-batch-processing",
      "number": "01",
      "courseId": "big-data-processing",
      "applicationName": "HDFS Batch Studio",
      "title": {
        "en": "HDFS Batch Processing",
        "uk": "Пакетна обробка файлів у HDFS"
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Working with Big Data in HDFS",
          "uk": "Робота з Big Data у HDFS"
        },
        "goal": {
          "en": "Learn HDFS storage and file operations, then integrate batch MapReduce processing.",
          "uk": "Ознайомитися з HDFS і набути практичних навичок роботи з файлами та пакетною обробкою MapReduce."
        },
        "statement": {
          "en": "Variant 9: implement batch file processing in HDFS with MapReduce and integrate it into the application. The teacher permits C#: the application, mapper and reducer are implemented in C#; Apache Hadoop provides the real HDFS and Hadoop Streaming framework. Include the base upload, read, count, write and directory-listing workflow, a step-by-step protocol and answers to all ten control questions.",
          "uk": "Реалізувати задачу пакетної обробки файлів у HDFS з використанням MapReduce та інтегрувати її в існуючий Java-застосунок. За дозволом викладача реалізацію виконано на C#: застосунок, mapper і reducer написані мовою C#, а справжні HDFS та Hadoop Streaming надає Apache Hadoop. Також виконано базовий цикл завантаження, читання, підрахунку рядків, запису результату й перегляду каталогу. Потрібні покроковий протокол та відповіді на десять контрольних питань."
        },
        "inputs": {
          "en": "Edit 1–12 UTF-8 text files, each up to 64 KiB, and run the batch. The private teaching runtime uses one NameNode, one DataNode, replication 1 and the local MapReduce runner. C# mappers emit one record per line; C# reducers aggregate by relative file path. Empty files are retained with zero lines. The interface reports actual HDFS files and Hadoop job counters. Storage is temporary and tied to the runtime instance.",
          "uk": "Задайте від 1 до 12 UTF-8 текстових файлів розміром до 64 KiB кожен і запустіть пакетну обробку. Навчальне середовище містить справжні NameNode та DataNode, реплікацію 1 і локальний рушій MapReduce. C# mapper створює запис для кожного рядка, C# reducer підсумовує за відносним шляхом файла. Порожні файли зберігаються з нульовою кількістю рядків. Інтерфейс показує фактичні файли HDFS та лічильники Hadoop. Сховище тимчасове й належить поточному екземпляру."
        },
        "theory": [
          {
            "number": 1,
            "question": {
              "en": "What is HDFS and what role does it play in the Hadoop ecosystem?",
              "uk": "Що таке HDFS та яку роль він відіграє в екосистемі Hadoop?"
            }
          },
          {
            "number": 2,
            "question": {
              "en": "What are the main HDFS architecture components and their functions?",
              "uk": "Які основні компоненти входять до архітектури HDFS та які функції вони виконують?"
            }
          },
          {
            "number": 3,
            "question": {
              "en": "Why does HDFS split files into blocks and what are the benefits?",
              "uk": "Чому файли у HDFS поділяються на блоки та які переваги це забезпечує?"
            }
          },
          {
            "number": 4,
            "question": {
              "en": "How does a NameNode differ from a Secondary NameNode?",
              "uk": "У чому полягає відмінність між NameNode та Secondary NameNode?"
            }
          },
          {
            "number": 5,
            "question": {
              "en": "Which read and write operations are available in HDFS?",
              "uk": "Які основні операції читання та запису можна виконувати у файловій системі HDFS?"
            }
          },
          {
            "number": 6,
            "question": {
              "en": "How does HDFS protect data when nodes fail?",
              "uk": "Як HDFS забезпечує відмовостійкість та збереження даних при виході з ладу вузлів?"
            }
          },
          {
            "number": 7,
            "question": {
              "en": "Which authentication and data access controls does HDFS provide?",
              "uk": "Які механізми автентифікації та контролю доступу до даних передбачені в HDFS?"
            }
          },
          {
            "number": 8,
            "question": {
              "en": "How do local filesystems and HDFS differ for big data processing?",
              "uk": "Які є відмінності між локальною файловою системою та HDFS у контексті обробки великих даних?"
            }
          },
          {
            "number": 9,
            "question": {
              "en": "How is HDFS scaled and why is horizontal scaling important?",
              "uk": "Як здійснюється масштабування HDFS та яке значення має горизонтальне масштабування?"
            }
          },
          {
            "number": 10,
            "question": {
              "en": "How can a Java application interact with HDFS and what are practical examples?",
              "uk": "Яким чином Java-застосунок може взаємодіяти з HDFS і які приклади практичного використання цього підходу можна навести?"
            }
          }
        ]
      },
      "description": {
        "en": "Upload text batches to real HDFS and count lines using C# Hadoop Streaming mappers and reducers. Inspect output files, checksums, directories and job counters.",
        "uk": "Завантажуйте пакети текстових файлів у справжню HDFS і підраховуйте рядки через C# mapper та reducer у Hadoop Streaming. Переглядайте вихідні файли, контрольні суми, каталоги й лічильники задачі."
      },
      "technologies": [
        "C#",
        "ASP.NET Core 8",
        "HDFS 3.3.6",
        "Hadoop Streaming",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "WebHDFS",
        "MapReduce",
        "C# mapper / reducer",
        "SHA-256"
      ],
      "state": "online",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/big-data-processing/01-hdfs-batch-processing",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/01-hdfs-batch-processing/IMPLEMENTATION.md",
      "runCommand": "cd 01-hdfs-batch-processing\ndocker build -t hdfs-batch-processing .\ndocker run --rm -p 5063:80 hdfs-batch-processing",
      "launchNote": {
        "en": "Use Docker with Linux containers. The image includes .NET 8 and Apache Hadoop runtime dependencies. Open http://localhost:5063/apps/hdfs-batch-processing/.",
        "uk": "Потрібен Docker із Linux-контейнерами. Образ містить .NET 8 та залежності Apache Hadoop. Відкрийте http://localhost:5063/apps/hdfs-batch-processing/."
      },
      "visualKind": "hdfs",
      "stats": {},
      "modelTitle": {
        "en": "Files in. Counted in HDFS.",
        "uk": "Файли та результати у HDFS."
      },
      "modelCaption": {
        "en": "Pipeline illustration. Actual file contents and MapReduce counters are computed by Apache Hadoop with C# Streaming processes.",
        "uk": "Ілюстрація конвеєра. Фактичні результати й лічильники MapReduce обчислює Apache Hadoop із C# Streaming-процесами."
      },
      "features": {
        "en": [
          "Edit and upload UTF-8 files through WebHDFS.",
          "Run real Hadoop Streaming with C# mapper and reducer.",
          "Inspect counts, checksums, output files and HDFS directory entries.",
          "Review the assignment, actual runtime mode and all ten control answers."
        ],
        "uk": [
          "Редагуйте та завантажуйте UTF-8 файли через WebHDFS.",
          "Запускайте справжній Hadoop Streaming із C# mapper та reducer.",
          "Переглядайте кількість рядків, SHA-256, результати й записи каталогів HDFS.",
          "Читайте умову, параметри навчального середовища та відповіді на десять контрольних питань."
        ]
      },
      "status": "completed",
      "verificationChecks": 13,
      "reportUrl": "https://github.com/Nikruto-1/University-Projects/raw/refs/heads/big-data-processing/reports/01-hdfs-batch-processing/Big_Data_01_Kosmachevskyi.docx",
      "verificationUrl": "https://github.com/Nikruto-1/University-Projects/blob/big-data-processing/reports/01-hdfs-batch-processing/verification.json",
      "appPath": "/apps/hdfs-batch-processing/"
    },
    {
      "id": "module-01-ebook-recommendations",
      "number": "M01",
      "kind": "module",
      "courseId": "recommendation-systems",
      "title": {
        "en": "E-book Recommendations",
        "uk": "Рекомендації електронних книг"
      },
      "applicationName": "Genre Atlas",
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Module 1 — E-book Recommendation System",
          "uk": "Модульний контроль №1 — рекомендаційна система електронних книг"
        },
        "goal": {
          "en": "Recommend unread e-books using similar readers and genre-based book clustering.",
          "uk": "Рекомендувати непрочитані електронні книги на основі схожих читачів та кластеризації книг за жанрами."
        },
        "statement": {
          "en": "Develop a system that recommends e-books from user preferences. Use collaborative filtering and cluster books by genre. Collect or generate read-book data and user ratings. Use user-based collaborative filtering to recommend books read by similar users. Implement genre clustering to improve recommendations. A console interface is permitted. Answer theoretical questions 9, 19 and 29.",
          "uk": "Розробіть систему, яка рекомендуватиме електронні книги користувачам на основі їхніх вподобань. Використайте колаборативну фільтрацію та кластеризацію книг за жанрами. Зберіть або згенеруйте дані про прочитані книги та рейтинги від користувачів. Використайте колаборативну фільтрацію для рекомендацій книг, які читають схожі користувачі. Реалізуйте кластеризацію книг за жанрами для покращення рекомендацій. Консольний інтерфейс дозволено. Дайте відповіді на теоретичні питання 9, 19 і 29."
        },
        "theory": [
          {
            "number": 9,
            "question": {
              "en": "What is the essence of SVD (Singular Value Decomposition) for recommendation systems?",
              "uk": "У чому суть алгоритму SVD (Singular Value Decomposition) для рекомендаційних систем?"
            }
          },
          {
            "number": 19,
            "question": {
              "en": "How can graphs be used in recommendation systems?",
              "uk": "Як можна використовувати графи в рекомендаційних системах?"
            }
          },
          {
            "number": 29,
            "question": {
              "en": "Describe the procedure for calculating cosine similarity in a recommendation system.",
              "uk": "Опишіть процедуру розрахунку cosine similarity для рекомендаційної системи."
            }
          }
        ],
        "inputs": {
          "en": "A reproducible synthetic teaching dataset contains fictional books, genre tags and user ratings on a 1–5 scale. It is generated for this assignment, as allowed by the handout. User-based CF estimates ratings; KMeans clusters genre vectors. The blend weight controls the contribution of genre-cluster preferences. Evaluation compares CF, the combined ranking and a popularity baseline on the same held-out interactions.",
          "uk": "Відтворюваний змодельований навчальний набір містить вигадані книги, жанрові теги та оцінки користувачів за шкалою 1–5. Дані згенеровано для цієї задачі, як дозволяє умова. User-based CF прогнозує оцінки; KMeans кластеризує жанрові вектори. Вага змішування визначає внесок жанрових уподобань. Оцінювання порівнює CF, комбіноване ранжування та базову популярність на однакових відкладених взаємодіях."
        }
      },
      "description": {
        "en": "Discover e-books through similar readers and genre clusters. Inspect the neighbors, adjust the blend, edit ratings and compare held-out Precision@K and Recall@K.",
        "uk": "Знаходьте електронні книги через схожих читачів і жанрові кластери. Переглядайте сусідів, змінюйте вагу змішування, редагуйте оцінки та порівнюйте контрольні Precision@K і Recall@K."
      },
      "technologies": [
        "Python",
        "Flask",
        "NumPy",
        "scikit-learn",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "User-based collaborative filtering",
        "Cosine similarity",
        "KMeans genre clustering",
        "Precision@K / Recall@K"
      ],
      "state": "online",
      "appPath": "/apps/ebook-recommendations/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems/module-01-ebook-recommendations",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/recommendation-systems/module-01-ebook-recommendations/IMPLEMENTATION.md",
      "runCommand": "cd module-01-ebook-recommendations\npython -m venv .venv\n.venv\\Scripts\\python -m pip install -r requirements.txt\n.venv\\Scripts\\python src/cli.py\n.venv\\Scripts\\python src/app.py --port 5062",
      "launchNote": {
        "en": "Run these commands in PowerShell. Requires Git and Python 3.12. The console and web interface share one calculation engine.",
        "uk": "Виконайте ці команди у PowerShell. Потрібні Git та Python 3.12. Консоль та вебінтерфейс використовують спільне обчислювальне ядро."
      },
      "visualKind": "ebookgenres",
      "stats": {},
      "modelTitle": {
        "en": "Similar readers. Genre-aware discovery.",
        "uk": "Схожі читачі та жанрові вподобання."
      },
      "modelCaption": {
        "en": "Algorithm illustration. Actual neighbors, genre clusters and measured ranking quality are calculated in the application.",
        "uk": "Ілюстрація алгоритму. Фактичні сусіди, жанрові кластери та контрольна якість ранжування обчислюються в застосунку."
      },
      "features": {
        "en": [
          "Recommend unread e-books using similar readers.",
          "Cluster multi-label genre vectors with KMeans and inspect each cluster.",
          "Adjust the CF and cluster blend; edit the input ratings.",
          "Compare Precision@K and Recall@K on held-out data and export the result."
        ],
        "uk": [
          "Рекомендуйте непрочитані електронні книги за оцінками схожих читачів.",
          "Кластеризуйте жанрові вектори KMeans і переглядайте склад кластерів.",
          "Змінюйте вагу CF та жанрових уподобань і редагуйте вхідні оцінки.",
          "Порівнюйте Precision@K і Recall@K на відкладених даних та експортуйте результат."
        ]
      }
    },
    {
      "id": "03-svd-book-recommendations",
      "number": "03",
      "courseId": "recommendation-systems",
      "title": {
        "en": "SVD Book Recommendations",
        "uk": "SVD-рекомендації книжок"
      },
      "applicationName": "Latent Shelf",
      "assignment": {
        "topic": {
          "en": "The SVD Decomposition Approach to Building Recommendation Systems",
          "uk": "Підхід SVD розкладання при побудові рекомендаційних систем"
        },
        "goal": {
          "en": "Learn how to use singular value decomposition to build recommendation systems.",
          "uk": "Засвоєння можливостей використання SVD розкладання для створення рекомендаційних систем."
        },
        "statement": {
          "en": "Study the assignment materials. Run every provided MovieLens example and present the results as screenshots and text. Choose a recommendation dataset from Kaggle that differs from the example, and implement SVD decomposition. Create a desktop or web interface to manage data, enter and inspect inputs, and display the results of SVD decomposition. Prepare a report and answer the control questions.",
          "uk": "Ознайомитися з матеріалами роботи. Перевірити роботу всіх представлених прикладів MovieLens, результати навести у вигляді скріншотів і тексту. Обрати датасет з Kaggle для побудови рекомендаційних систем, відмінний від розглянутого, та розробити програмний код реалізації SVD розкладання. Створити графічний інтерфейс (десктопний чи веб) для управління даними, задання, введення й перегляду вхідних даних та виведення результатів SVD розкладання. Оформити звіт і відповісти на контрольні питання."
        },
        "inputs": {
          "en": "Book-Crossing is the independent Kaggle dataset; MovieLens Small is retained for the handout examples. Both use documented subsets of real ratings. Choose the number of singular components k and inspect U, Sigma, V transpose, the reconstructed matrix and held-out RMSE. Zero-fill reproduces the example; the centered mode decomposes observed user-mean residuals, then restores the mean offset. Evaluation uses training data only and the same reproducible 80/20 split. There are no individual variants.",
          "uk": "Для власної реалізації використано Book-Crossing із Kaggle; MovieLens Small збережено для прикладів методички. Обидва набори містять задокументовані вибірки реальних оцінок. Оберіть кількість сингулярних компонент k та перегляньте U, Sigma, транспоновану V, відновлену матрицю й контрольний RMSE. Нульове заповнення відтворює приклад; центрований режим розкладає відомі відхилення від середньої оцінки користувача й повертає середнє зміщення. Оцінювання використовує лише навчальні дані та однаковий відтворюваний поділ 80/20. Індивідуальних варіантів немає."
        },
        "theory": [
          {
            "number": 1,
            "question": {
              "en": "Explain the essence of SVD.",
              "uk": "Поясніть, у чому полягає сутність SVD перетворення."
            }
          },
          {
            "number": 2,
            "question": {
              "en": "Describe tools for implementing SVD in Python.",
              "uk": "Опишіть засоби реалізації SVD мовою Python."
            }
          },
          {
            "number": 3,
            "question": {
              "en": "Describe how a similarity matrix is obtained.",
              "uk": "Охарактеризуйте процес отримання матриці схожості."
            }
          },
          {
            "number": 4,
            "question": {
              "en": "Explain which model evaluation metrics can be used with SVD.",
              "uk": "Поясніть, які метрики оцінки моделей можна застосувати для проведення SVD."
            }
          },
          {
            "number": 5,
            "question": {
              "en": "Describe the functionality of scipy.sparse.linalg.",
              "uk": "Опишіть функціонал залежності scipy.sparse.linalg."
            }
          }
        ]
      },
      "description": {
        "en": "Explore a book rating matrix through truncated SVD. Change k, inspect singular values and factors, reconstruct ratings, and compare zero-fill with user-mean centering on the same held-out data. Includes a reproducible MovieLens workflow.",
        "uk": "Досліджуйте матрицю оцінок книжок через усічене SVD. Змінюйте k, переглядайте сингулярні числа та фактори, відновлюйте оцінки й порівнюйте нульове заповнення з центруванням за середнім користувача на однакових відкладених даних. Доступні відтворювані приклади MovieLens."
      },
      "technologies": [
        "Python",
        "Flask",
        "NumPy",
        "SciPy",
        "pandas",
        "scikit-learn",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "Truncated SVD (SciPy svds)",
        "User-mean centering",
        "RMSE / MAE"
      ],
      "state": "online",
      "appPath": "/apps/svd-book-recommendations/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems/03-svd-book-recommendations",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/recommendation-systems/03-svd-book-recommendations/IMPLEMENTATION.md",
      "runCommand": "cd 03-svd-book-recommendations\npython -m venv .venv\n.venv\\Scripts\\python -m pip install -r requirements.txt\n.venv\\Scripts\\python src/app.py --port 5061",
      "launchNote": {
        "en": "Run these commands in PowerShell. Requires Git and Python 3.12.",
        "uk": "Виконайте ці команди у PowerShell. Потрібні Git та Python 3.12."
      },
      "visualKind": "svd",
      "stats": {
        "methods": 1
      },
      "modelTitle": {
        "en": "The rating matrix, decomposed.",
        "uk": "Розкладання матриці оцінок."
      },
      "modelCaption": {
        "en": "SVD concept illustration. A denotes the prepared matrix; centered predictions also restore each user’s mean offset. Actual factors are calculated in the application.",
        "uk": "Схема SVD. A позначає підготовлену матрицю; центровані прогнози також повертають середнє зміщення користувача. Фактичні фактори обчислюються в застосунку."
      },
      "features": {
        "en": [
          "Compute a rank-k approximation with scipy.sparse.linalg.svds and inspect the singular spectrum.",
          "View U, Sigma and V transpose, reconstructed values, energy and decomposition diagnostics.",
          "Edit or import ratings; compare raw and clipped prediction errors on an identical held-out split.",
          "Run the recorded MovieLens examples and export matrices, predictions and parameters."
        ],
        "uk": [
          "Обчислюйте наближення рангу k через scipy.sparse.linalg.svds і переглядайте сингулярний спектр.",
          "Досліджуйте U, Sigma та транспоновану V, відновлені значення, енергію й діагностику розкладання.",
          "Редагуйте або імпортуйте оцінки; порівнюйте похибки початкових та обмежених шкалою прогнозів на однаковому тестовому розбитті.",
          "Переглядайте виконані приклади MovieLens та експортуйте матриці, прогнози й параметри."
        ]
      }
    },
    {
      "id": "02-book-collaborative-filtering",
      "number": "02",
      "courseId": "recommendation-systems",
      "title": {
        "en": "Book Recommendations",
        "uk": "Рекомендації книжок"
      },
      "assignment": {
        "topic": {
          "en": "Collaborative Filtering in Recommendation Systems",
          "uk": "Колаборативна фільтрація у рекомендаційних системах"
        },
        "goal": {
          "en": "Learn how to use collaborative filtering to build recommendation systems.",
          "uk": "Засвоєння можливостей використання колаборативної фільтрації для створення рекомендаційних систем."
        },
        "statement": {
          "en": "Study the materials. Run all provided MovieLens examples and present results as screenshots and text. Choose a different recommendation dataset from Kaggle and implement both user-item and item-item filtering. Create a desktop or web interface to manage data, set similarity matrices, enter and inspect inputs, and display results. Prepare a report and answer the control questions.",
          "uk": "Ознайомитися з матеріалами роботи. Перевірити роботу всіх представлених прикладів MovieLens, результати навести у вигляді скріншотів і тексту. Обрати інший датасет з Kaggle для побудови рекомендаційних систем та розробити програмний код реалізації user-item filtering і item-item filtering. Створити графічний інтерфейс (десктопний чи веб) для управління даними, задання матриць схожості, введення й перегляду вхідних даних та виведення результатів. Оформити звіт і відповісти на контрольні питання."
        },
        "inputs": {
          "en": "The independent implementation uses explicit Book-Crossing book ratings from Kaggle. MovieLens Small is used separately to reproduce the examples. Bundled subsets contain real records; sources and selection rules are documented. Unknown ratings remain missing. Both methods share a reproducible 80/20 split and train-only similarities for evaluation. There are no individual variants.",
          "uk": "Власна реалізація використовує явні оцінки книжок Book-Crossing із Kaggle. MovieLens Small використовується окремо для перевірки прикладів. Вбудовані вибірки містять справжні записи; джерела й правила відбору задокументовано. Невідомі оцінки залишаються пропусками. Обидва методи мають однаковий відтворюваний поділ 80/20 та схожість лише за навчальними даними для оцінювання. Індивідуальних варіантів немає."
        },
        "theory": [
          {
            "number": 1,
            "question": {
              "en": "Name the advantages and disadvantages of collaborative filtering.",
              "uk": "Назвіть переваги та недоліки колаборативної фільтрації."
            }
          },
          {
            "number": 2,
            "question": {
              "en": "Explain user-item filtering and its practical applications.",
              "uk": "Поясніть, у чому сутність user-item filtering підходу, яким чином його можна використовувати на практиці?"
            }
          },
          {
            "number": 3,
            "question": {
              "en": "Explain item-item filtering and its practical applications.",
              "uk": "Поясніть, у чому сутність item-item filtering підходу, яким чином його можна використовувати на практиці?"
            }
          },
          {
            "number": 4,
            "question": {
              "en": "Describe RMSE and ways to implement it in software.",
              "uk": "Опишіть метрику RMSE та шляхи її програмної реалізації."
            }
          },
          {
            "number": 5,
            "question": {
              "en": "Justify external dependencies for recommendation systems in Python.",
              "uk": "Обґрунтуйте вибір зовнішніх залежностей для реалізації рекомендаційних систем засобами мови Python."
            }
          }
        ]
      },
      "applicationName": "Chapterwise",
      "launchNote": {
        "en": "Run these commands in PowerShell. Requires Git and Python 3.12.",
        "uk": "Виконайте ці команди у PowerShell. Потрібні Git та Python 3.12."
      },
      "description": {
        "en": "Discover books through readers with similar ratings or through similar books. Inspect inputs, edit similarity matrices, and compare both collaborative filtering methods using held-out predictions and RMSE. Includes separate MovieLens examples.",
        "uk": "Знаходьте книжки за оцінками схожих читачів або за схожістю книжок. Переглядайте дані, редагуйте матриці схожості та порівнюйте обидва методи колаборативної фільтрації за відкладеними прогнозами й RMSE. Доступні окремі приклади MovieLens."
      },
      "technologies": [
        "Python",
        "Flask",
        "NumPy",
        "pandas",
        "scikit-learn",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "User-based Collaborative Filtering",
        "Item-based Collaborative Filtering",
        "Cosine Similarity",
        "RMSE"
      ],
      "state": "online",
      "appPath": "/apps/book-collaborative-filtering/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems/02-book-collaborative-filtering",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/recommendation-systems/02-book-collaborative-filtering/IMPLEMENTATION.md",
      "runCommand": "cd 02-book-collaborative-filtering\npython -m venv .venv\n.venv\\Scripts\\python -m pip install -r requirements.txt\n.venv\\Scripts\\python src/app.py --port 5060",
      "visualKind": "books",
      "stats": {
        "methods": 2
      },
      "modelTitle": {
        "en": "A next read, found together.",
        "uk": "Наступна книжка за спільними вподобаннями."
      },
      "modelCaption": {
        "en": "Concept illustration: readers, ratings, and recommendations. Run the application to calculate results.",
        "uk": "Схема процесу: читачі, оцінки та рекомендації. Результати обчислюються після запуску."
      },
      "features": {
        "en": [
          "Run user-based and item-based filtering on real Book-Crossing ratings.",
          "Enter and inspect ratings, import a bounded dataset, and view or set similarity matrices.",
          "Compare held-out RMSE and coverage with the same seed and split for both methods.",
          "Reproduce MovieLens examples, inspect explanations, and export JSON or CSV."
        ],
        "uk": [
          "Запускайте user-based та item-based фільтрацію на справжніх оцінках Book-Crossing.",
          "Вводьте й переглядайте оцінки, імпортуйте вибірку та переглядайте або задавайте матриці схожості.",
          "Порівнюйте RMSE і покриття за однакових seed та поділу для двох методів.",
          "Відтворюйте приклади MovieLens, переглядайте пояснення й експортуйте JSON або CSV."
        ]
      }
    },
    {
      "id": "01-programming-recommendations",
      "number": "01",
      "courseId": "recommendation-systems",
      "title": {
        "en": "C# Learning Roadmaps",
        "uk": "Навчальні маршрути C#"
      },
      "assignment": {
        "topic": {
          "en": "Developing a Recommendation System Concept",
          "uk": "Розробка концепції рекомендаційної системи"
        },
        "goal": {
          "en": "Study the main characteristics, capabilities, and use of recommendation systems.",
          "uk": "Вивчення основних характеристик, можливостей та використання рекомендаційних систем."
        },
        "statement": {
          "en": "Study the supplied material. Choose a recommendation domain based on personal hobbies or research interests. Describe the system's purpose, design its structure, and formalize its use through four UML diagrams: use case, class, components, and sequence. Define at least five product or service types and five user types, and construct a preference matrix. Describe the usage logic and mathematical formalization of the proposed algorithms. Prepare a report and answer the control questions.",
          "uk": "Ознайомитися з матеріалами роботи. Довільним чином обрати тематику рекомендаційної системи за власними хобі чи науковими інтересами. Описати призначення рекомендаційної системи, спроєктувати її структуру та формалізувати процеси її використання шляхом створення 4 UML-діаграм: use case, class, components, sequence. Сформувати не менш як 5 типів товарів/послуг та 5 типів користувачів і побудувати для них матрицю переваг. Описати логіку використання та математичну формалізацію пропонованих алгоритмів. Оформити звіт і відповісти на контрольні питання."
        },
        "inputs": {
          "en": "Chosen domain: personalized C# learning roadmaps for web, desktop, cybersecurity, mobile development, machine learning, and DevOps. Matrix P (7 × 6) contains explicit interests in specializations; separate matrix R (7 × 13) illustrates ratings of individual learning blocks, with unknown values left empty. These are educational examples. The knowledge-based prototype combines interest matching with smoothed popularity and checks roadmap prerequisites. This assignment has no individual variants.",
          "uk": "Обрана область — персоналізовані навчальні маршрути C# для вебу, desktop, кібербезпеки, мобільної розробки, машинного навчання та DevOps. Матриця P (7 × 6) містить явні інтереси до напрямів; окрема матриця R (7 × 13) ілюструє оцінки конкретних навчальних блоків, із пропусками для невідомих значень. Це навчальні приклади. Прототип на основі знань поєднує відповідність інтересам зі згладженою популярністю та перевіряє передумови маршруту. У цій роботі немає індивідуальних варіантів."
        },
        "theory": [
          {
            "number": 1,
            "question": {
              "en": "List the characteristics used to describe recommendation systems.",
              "uk": "Наведіть список характеристик для опису рекомендаційних систем."
            }
          },
          {
            "number": 2,
            "question": {
              "en": "Give examples and approaches to building a preference matrix.",
              "uk": "Приклади та підходи побудови матриці переваг."
            }
          },
          {
            "number": 3,
            "question": {
              "en": "List and describe model-related problems of recommendation systems.",
              "uk": "Наведіть та опишіть модельні проблеми рекомендаційних систем."
            }
          },
          {
            "number": 4,
            "question": {
              "en": "List and describe infrastructure problems of recommendation systems.",
              "uk": "Наведіть та опишіть інфраструктурні проблеми рекомендаційних систем."
            }
          },
          {
            "number": 5,
            "question": {
              "en": "Describe popular recommendation systems in the modern world.",
              "uk": "Охарактеризуйте популярні існуючі рекомендаційні системи в сучасному світі."
            }
          }
        ]
      },
      "applicationName": "TechDiscovery",
      "description": {
        "en": "Choose a C# specialization and follow a learning roadmap from shared foundations to a practical project. The C# service checks prerequisites, computes progress and the next step, and explains recommendations based on an editable preference matrix. Includes six roadmaps and four UML diagrams.",
        "uk": "Оберіть спеціалізацію C# і пройдіть навчальний маршрут від спільної бази до практичного проєкту. Сервіс C# перевіряє передумови, обчислює прогрес і наступний крок та пояснює рекомендації за редагованою матрицею переваг. Доступні шість маршрутів і чотири UML-діаграми."
      },
      "technologies": [
        "C#",
        "ASP.NET Core 8",
        "HTML",
        "CSS",
        "JavaScript",
        "UML"
      ],
      "algorithms": [
        "Interest-Based Utility",
        "Smoothed Popularity",
        "Blended Scoring",
        "Prerequisite-Based Sequencing"
      ],
      "state": "online",
      "appPath": "/apps/programming-recommendations/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems/01-programming-recommendations",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/recommendation-systems/01-programming-recommendations/IMPLEMENTATION.md",
      "runCommand": "dotnet run --project 01-programming-recommendations/src/TechDiscovery/TechDiscovery.csproj --urls http://localhost:5059",
      "visualKind": "recommendations",
      "modelTitle": {
        "en": "One C# foundation. Six directions.",
        "uk": "Спільна база C#. Шість напрямів."
      },
      "modelCaption": {
        "en": "Seven profiles × six specializations. Topics unlock when their prerequisites are complete.",
        "uk": "Сім профілів × шість спеціалізацій. Теми відкриваються після опрацювання передумов."
      },
      "stats": {
        "profiles": 7,
        "categories": 6,
        "resources": 13
      },
      "features": {
        "en": [
          "Explore six C# roadmaps with shared foundations, dependencies, and official learning links.",
          "Track completed topics and find the next available step; progress is saved in this browser.",
          "Edit 42 category-interest values in P, inspect the separate example user–item ratings R, and compare three transparent scoring modes.",
          "Explore cold start, export JSON/CSV, and inspect the concept, mathematical model, and four UML diagrams."
        ],
        "uk": [
          "Переглядайте шість навчальних маршрутів C# зі спільною базою, залежностями й офіційними посиланнями.",
          "Позначайте опрацьовані теми й знаходьте наступний доступний крок; прогрес зберігається в цьому браузері.",
          "Редагуйте 42 значення інтересів P, переглядайте окремий приклад оцінок користувач–матеріал R і порівнюйте три прозорі режими ранжування.",
          "Досліджуйте холодний старт, експортуйте JSON/CSV і переглядайте концепцію, математичну модель та чотири UML-діаграми."
        ]
      }
    },
    {
      "id": "module-01-bee-production",
      "number": "M01",
      "kind": "module",
      "courseId": "computational-technologies",
      "title": {
        "en": "Module 1 · Bee Production Optimization",
        "uk": "Модуль 1 · Бджолина оптимізація виробництва"
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Computational Intelligence · Module 1",
          "uk": "Обчислювальний інтелект · Модуль №1"
        },
        "goal": {
          "en": "Complete variant 9: theoretical questions 9, 24, 39 and 54, and the ninth practical task on maximizing production profit with an Artificial Bee Colony.",
          "uk": "Виконати варіант 9: теоретичні питання 9, 24, 39 і 54 та дев’яте практичне завдання з максимізації виробничого прибутку бджолиним алгоритмом."
        },
        "statement": {
          "en": "Develop a console program that simulates the behavior of a bee swarm while optimizing a production process. The optimization objective is a function modeling profit as a function of the amount of resources used and equipment operating time. The program must model three types of individuals that exchange information about the solutions found and gradually search for the global maximum profit. The report should include code describing position updates, examples of runs with different resource amounts, and screenshots showing the stages of algorithm convergence. Execution time must be measured in a series of experiments with different numbers of generations, followed by conclusions about the effectiveness of swarm methods in economic planning problems.",
          "uk": "Розробити консольну програму, яка імітує поведінку пчолиного рою під час оптимізації виробничого процесу. Об’єктом оптимізації є функція, що моделює прибуток залежно від кількості використаних ресурсів і часу роботи обладнання. Програма повинна моделювати три типи особин, які обмінюються інформацією про знайдені розв’язки, та поступово шукати глобальний максимум прибутку. У звіті слід подати код, що описує оновлення позицій особин, приклади запусків із різними обсягами ресурсів, а також скріншоти, які показують етапи збіжності алгоритму. Часові витрати необхідно виміряти під час виконання серії експериментів із різною кількістю поколінь, після чого зробити висновки щодо ефективності використання ройових методів у задачах економічного планування."
        },
        "inputs": {
          "en": "Explicit educational model assumptions, since the assignment supplies no numeric function: maximize P(r,t) = 10r + 40t + 0.4rt − 0.1r² − 4t² − C, with 10 ≤ r ≤ R and 1 ≤ t ≤ T. Defaults: R = 100 resource units, T = 16 hours, C = 100 cost units. Profit is in arbitrary units. Sources N represent N employed and N onlooker bees; scouts replace abandoned sources. Generations are full ABC cycles. The console and web application share the same C# algorithm; the independent reference is calculated outside the timed search.",
          "uk": "Явні припущення навчальної моделі, оскільки умова не задає числової функції: максимізувати P(r,t) = 10r + 40t + 0.4rt − 0.1r² − 4t² − C, де 10 ≤ r ≤ R і 1 ≤ t ≤ T. Типово R = 100 одиниць ресурсу, T = 16 годин, C = 100 одиниць витрат. Прибуток — в умовних одиницях. N джерел відповідають N працівницям і N спостерігачам; розвідниці замінюють покинуті джерела. Покоління — повні цикли ABC. Консольний і вебзастосунок використовують спільний алгоритм C#; незалежний контрольний максимум обчислюється поза вимірюваним пошуком."
        },
        "theory": [
          {
            "number": 9,
            "question": {
              "en": "Specifics of applying ant algorithms to computational intelligence problems.",
              "uk": "Специфіка застосування мурашиних алгоритмів для вирішення задач ОІ"
            }
          },
          {
            "number": 24,
            "question": {
              "en": "Features of using evolutionary programming in control problems.",
              "uk": "Особливості використання еволюційного програмування в задачах управління"
            }
          },
          {
            "number": 39,
            "question": {
              "en": "What is the ant colony algorithm (ACO) for routing problems? Describe the role of pheromones and heuristics.",
              "uk": "Що таке мурашиний алгоритм (ACO) для задач маршрутизації? Опишіть роль феромонів і евристики."
            },
            "code": "prob = (pheromone[i,j]**a) * (eta[i,j]**b)\nprob /= prob.sum()"
          },
          {
            "number": 54,
            "question": {
              "en": "What is gradient boosting, and how is the model updated at each iteration?",
              "uk": "Що таке градієнтний бустинг і як оновлюється модель на кожній ітерації?"
            },
            "code": "residuals = y - F_prev(x)\ntree = fit_tree(x, residuals)\nF = F_prev + lr * tree.predict(x)"
          }
        ]
      },
      "applicationName": "BeeProduction",
      "description": {
        "en": "Maximize production profit with an Artificial Bee Colony using the same C# core as the original console program. Configure the search, inspect convergence and the profit landscape, and compare repeated experiments with an independent constrained reference.",
        "uk": "Максимізуйте прибуток виробництва за допомогою Artificial Bee Colony зі спільним ядром C# оригінальної консольної програми. Налаштовуйте пошук, досліджуйте збіжність і поверхню прибутку та порівнюйте повторні експерименти з незалежним контрольним максимумом з урахуванням меж."
      },
      "technologies": [
        "C#",
        "ASP.NET Core 8",
        "HTML",
        "CSS",
        "JavaScript",
        "SVG"
      ],
      "algorithms": [
        "Artificial Bee Colony (ABC)"
      ],
      "state": "online",
      "appPath": "/apps/bee-production/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/module-01-bee-production",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/module-01-bee-production/IMPLEMENTATION.md",
      "runCommand": "dotnet run --project module-01-bee-production/src/BeeProductionWeb --urls http://localhost:5058",
      "visualKind": "beeproduction",
      "modelTitle": {
        "en": "Resources. Time. A better production plan.",
        "uk": "Ресурси. Час. Кращий виробничий план."
      },
      "modelCaption": {
        "en": "Illustration of the assumed profit model · default reference r = 66.67, t = 8.33, P = 400 · not a measured ABC run.",
        "uk": "Ілюстрація прийнятої моделі прибутку · типовий контрольний максимум r = 66.67, t = 8.33, P = 400 · не результат запуску ABC."
      },
      "features": {
        "en": [
          "Set resource and equipment-time bounds, fixed cost, sources, cycles, abandonment limit, and a reproducible seed.",
          "Explore employed, onlooker, and scout roles, best and mean profit history, a profit heatmap, and an independent constrained reference.",
          "Compare resource caps and cycle counts across repeated seeds, with summary statistics, measured execution times, and JSON/CSV exports.",
          "Read the original four theory questions for variant 9 and their explanations alongside the working practical implementation."
        ],
        "uk": [
          "Задавайте межі ресурсу й часу обладнання, постійні витрати, кількість джерел і циклів, поріг застою та відтворюваний seed.",
          "Досліджуйте ролі працівниць, спостерігачів і розвідниць, історію найкращого та середнього прибутку, теплову карту й незалежний контрольний максимум з урахуванням меж.",
          "Порівнюйте запаси ресурсу й кількості циклів за повторними seed, зі зведеною статистикою, виміряним часом виконання та експортом JSON/CSV.",
          "Переглядайте чотири оригінальні теоретичні питання варіанта 9 та пояснення поряд із робочою практичною реалізацією."
        ]
      }
    },
    {
      "id": "03-ant-colony-pavilion",
      "number": "03",
      "courseId": "computational-technologies",
      "title": {
        "en": "Ant Colony Pavilion Planning",
        "uk": "Мурашині алгоритми у павільйоні"
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Development and Deployment of Ant Algorithms",
          "uk": "Особливості розробки та впровадження мурашиних алгоритмів"
        },
        "goal": {
          "en": "Study software implementation of ant algorithms and gain practical skills in deploying them to find optimal solutions.",
          "uk": "Вивчення особливостей програмної реалізації та набуття навичок впровадження мурашиних алгоритмів для пошуку оптимальних рішень."
        },
        "statement": {
          "en": "Optimize the placement of mobile retail equipment in an exhibition pavilion. Use an ant algorithm to minimize travel distance between service points. Compare final solution quality, differences between repeated runs, and memory use. Visualize spatial layouts with the sequence of movements.",
          "uk": "Дев’яте завдання стосується оптимізації розміщення пересувного торгового обладнання у виставковому павільйоні. Мурашиний алгоритм використовується для мінімізації відстані пересування між точками обслуговування. Порівняння зосереджене на якості остаточного розв’язку, різниці між повторними запусками та використанні пам’яті. Візуалізація відображає просторові схеми з послідовністю пересувань."
        },
        "inputs": {
          "en": "Model assumptions: one mobile module visits fixed service points in a 100 × 70 m pavilion. The algorithms optimize the order of successive placements. Coordinates are illustrative and editable, distances are Euclidean, and returning to the start is optional. Compare Ant System and Max–Min Ant System from the practical example.",
          "uk": "Припущення моделі: один пересувний модуль послідовно розміщується у фіксованих точках обслуговування павільйону 100 × 70 м. Алгоритми оптимізують порядок цих розміщень. Координати умовні й редаговані, відстані евклідові; повернення до старту можна вимкнути. Порівнюються Ant System і Max–Min Ant System із практичного прикладу."
        }
      },
      "applicationName": "Pavilion Routes",
      "description": {
        "en": "Plan a mobile retail module’s route through an exhibition pavilion with Ant System and Max–Min Ant System. Edit the layout, compare repeated runs, inspect pheromones, and measure managed allocations and working-array payload.",
        "uk": "Планування послідовності переміщень торгового модуля методами Ant System та Max–Min Ant System. Редагуйте схему павільйону, порівнюйте повторні запуски, переглядайте феромони й аналізуйте виділену керовану пам’ять та обсяг робочих масивів."
      },
      "technologies": [
        "C#",
        "ASP.NET Core 8",
        "HTML",
        "CSS",
        "JavaScript",
        "SVG"
      ],
      "algorithms": [
        "Ant System (AS)",
        "Max–Min Ant System (MMAS)"
      ],
      "state": "online",
      "appPath": "/apps/ant-colony-pavilion/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/03-ant-colony-pavilion",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/03-ant-colony-pavilion/IMPLEMENTATION.md",
      "runCommand": "dotnet run --project 03-ant-colony-pavilion/src/PavilionPlanner/PavilionPlanner.csproj --urls http://localhost:5057",
      "visualKind": "pavilion",
      "modelTitle": {
        "en": "One pavilion. A better sequence.",
        "uk": "Павільйон. Краща послідовність."
      },
      "stats": {
        "points": 12,
        "methods": 2,
        "trials": 10
      },
      "features": {
        "en": [
          "Run AS or MMAS with configurable ants, iterations, pheromone parameters, and a reproducible seed.",
          "Edit service-point coordinates, generate layouts of 3–40 points, and choose an open or closed route.",
          "Compare route quality, sample standard deviation, convergence, time, managed allocations, and estimated working-array bytes.",
          "View spatial routes, movement order, pheromone intensity, and an exact reference for layouts of up to 14 points."
        ],
        "uk": [
          "Запускайте AS або MMAS із власними кількістю мурах, ітерацій, параметрами феромону та відтворюваним seed.",
          "Редагуйте координати, створюйте схеми з 3–40 точок і обирайте відкритий або замкнений маршрут.",
          "Порівнюйте якість маршруту, вибіркове стандартне відхилення, збіжність, час, виділену керовану пам’ять та оцінку робочих масивів.",
          "Переглядайте просторові маршрути, порядок переміщень, феромони й точний еталон для схем до 14 точок."
        ]
      }
    },
    {
      "id": "02-genetic-game-strategies",
      "number": "02",
      "courseId": "computational-technologies",
      "title": {
        "en": "Genetic Game Strategies",
        "uk": "Генетичні ігрові стратегії"
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Using Genetic Algorithms",
          "uk": "Специфіка використання генетичних алгоритмів"
        },
        "goal": {
          "en": "Study the key capabilities of genetic algorithms and gain practical experience in using them to solve optimization problems.",
          "uk": "Вивчення ключових можливостей та отримання навичок використання генетичних алгоритмів для вирішення оптимізаційних завдань."
        },
        "statement": {
          "en": "Artificial intelligence for games. Apply a coevolutionary algorithm and a steady-state algorithm to model strategies in a multiplayer game. Compare the number of winning strategies, the ability to adapt to opponents’ actions, and the efficiency of computational resource use.",
          "uk": "Штучний інтелект для ігор. Необхідно застосувати коеволюційний алгоритм та алгоритм зі сталим станом для моделювання стратегій у багатокористувацькій грі. Порівняння здійснюється за кількістю виграшних стратегій, здатністю адаптуватися до дій суперників та ефективністю використання обчислювальних ресурсів."
        },
        "inputs": {
          "en": "Model the game as a sequence of decisions with discrete actions from 0 to 4 for each agent. Use three opponent strategy templates: aggressive, defensive, and random. The numerical payoff matrix for pairwise interactions ranges from −10 to +10. Use up to five initial game configurations. Define five experimental scenarios with matches of 50 or 100 turns, and measure the win percentage and adaptation roughness.",
          "uk": "Формалізуйте гру як поступову послідовність рішень з дискретними діями від 0 до 4 для кожного агента. Надається набір стратегій противника три шаблони агресивна оборонна випадкова. Платіжна матриця для пар взаємодій числова з діапазоном від -10 до +10. Набір станів гри початковий до п’яти різних стартових конфігурацій. Для експериментів визначте п’ять сценаріїв довжини матчу 50 100 ходів і заміряйте відсоток виграшів і шорсткість адаптації."
        }
      },
      "applicationName": "GeneticArena",
      "description": {
        "en": "Evolve reactive game strategies with competitive coevolution and a steady-state genetic algorithm. Configure the payoff matrix, run repeated experiments, inspect adaptation to changing opponents, and replay a match turn by turn.",
        "uk": "Еволюція реактивних ігрових стратегій за допомогою конкурентної коеволюції та генетичного алгоритму зі сталим станом. Налаштовуйте платіжну матрицю, порівнюйте повторні запуски, аналізуйте реакцію на зміну суперника та переглядайте матч покроково."
      },
      "technologies": [
        "C#",
        "ASP.NET Core 8",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "Competitive Coevolution",
        "Steady-State Genetic Algorithm"
      ],
      "state": "online",
      "appPath": "/apps/genetic-game-strategies/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/02-genetic-game-strategies",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/02-genetic-game-strategies/IMPLEMENTATION.md",
      "runCommand": "dotnet run --project 02-genetic-game-strategies/src/GeneticArena/GeneticArena.csproj --urls http://localhost:5056",
      "visualKind": "game",
      "modelTitle": {
        "en": "Evolving game strategies",
        "uk": "Еволюція ігрових стратегій"
      },
      "stats": {
        "actions": 5,
        "scenarios": 5,
        "methods": 2
      },
      "features": {
        "en": [
          "Run competitive coevolution or steady-state evolution with configurable population, generations, mutation, crossover, and seed.",
          "Edit the 5 × 5 payoff matrix and evaluate against aggressive, defensive, and random opponent templates.",
          "Compare winning strategies, win rates, adaptation roughness, evaluation counts, simulated turns, and execution time.",
          "Inspect five scenarios of 50 or 100 turns, convergence and adaptation charts, and a turn-by-turn match replay."
        ],
        "uk": [
          "Запускайте конкурентну коеволюцію або еволюцію зі сталим станом із власними розміром популяції, поколіннями, мутацією, схрещуванням і seed.",
          "Редагуйте платіжну матрицю 5 × 5 і перевіряйте стратегії проти агресивного, оборонного та випадкового суперників.",
          "Порівнюйте виграшні стратегії, відсоток перемог, шорсткість адаптації, кількість оцінювань, змодельовані ходи та час виконання.",
          "Досліджуйте п’ять сценаріїв на 50 або 100 ходів, графіки збіжності й адаптації та покроковий повтор матчу."
        ]
      }
    },
    {
      "id": "01-swarm-intelligence",
      "number": "01",
      "courseId": "computational-technologies",
      "title": {
        "en": "Swarm Intelligence",
        "uk": "Ройовий інтелект"
      },
      "assignment": {
        "variant": 9,
        "topic": {
          "en": "Implementation Features of Swarm Intelligence Methods",
          "uk": "Особливості реалізації методів ройового інтелекту"
        },
        "goal": {
          "en": "Study the properties and purpose of swarm intelligence methods and gain practical experience in applying them.",
          "uk": "Вивчення властивостей, призначення та отримання навичок практичного застосування методів ройового інтелекту."
        },
        "statement": {
          "en": "Implement Particle Swarm Optimization, Artificial Bee Colony, and Cuckoo Search for optimal university class timetabling. Account for constraints on classrooms, time, and teacher availability. Compare timetable quality by the number of constraint violations. Conduct a series of experiments with different algorithm parameters and present the results in tables and charts.",
          "uk": "Реалізуйте алгоритм рою частинок, штучний бджолиний алгоритм та пошук зозулі для задачі оптимального планування розкладу занять в університеті. Врахуйте обмеження за аудиторіями, часом та зайнятістю викладачів. Порівняйте якість розкладів за кількістю порушень обмежень. Проведіть серію експериментів для різних параметрів алгоритмів і представте результати у вигляді таблиць та діаграм."
        }
      },
      "applicationName": "SwarmTimetable",
      "description": {
        "en": "A C# and ASP.NET Core 8 application that optimizes a university timetable with PSO, Artificial Bee Colony, and Cuckoo Search. Configure runs, compare results, and inspect scheduling conflicts.",
        "uk": "Застосунок на C# та ASP.NET Core 8 для оптимізації університетського розкладу методами PSO, Artificial Bee Colony та Cuckoo Search. Налаштовуйте запуски, порівнюйте результати та аналізуйте конфлікти розкладу."
      },
      "technologies": [
        "C#",
        "ASP.NET Core 8",
        "HTML",
        "CSS",
        "JavaScript"
      ],
      "algorithms": [
        "Particle Swarm Optimization (PSO)",
        "Artificial Bee Colony (ABC)",
        "Cuckoo Search"
      ],
      "state": "online",
      "appPath": "/apps/swarm-intelligence/",
      "sourceUrl": "https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/01-swarm-intelligence",
      "readmeUrl": "https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/01-swarm-intelligence/IMPLEMENTATION.md",
      "runCommand": "dotnet run --project 01-swarm-intelligence/src/SwarmTimetable/SwarmTimetable.csproj --urls http://localhost:5055",
      "stats": {
        "lessons": 18,
        "rooms": 3,
        "slots": 9
      },
      "features": {
        "en": [
          "Run PSO, ABC, or Cuckoo Search with configurable parameters and a reproducible random seed.",
          "View the generated timetable, filter by student group, and export it as CSV.",
          "Inspect room, teacher, and group conflicts, capacity limits, and unavailable time slots.",
          "Compare all three algorithms across repeated runs and inspect convergence charts."
        ],
        "uk": [
          "Запускайте PSO, ABC або Cuckoo Search із власними параметрами та відтворюваним seed.",
          "Переглядайте сформований розклад, фільтруйте його за групою та експортуйте в CSV.",
          "Аналізуйте конфлікти аудиторій, викладачів і груп, місткість та недоступні часові слоти.",
          "Порівнюйте всі три алгоритми в серіях повторів і переглядайте графіки збіжності."
        ]
      }
    }
  ]
};
