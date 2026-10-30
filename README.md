# Обчислювальні технології

Виконані роботи з предмета «Обчислювальні технології». Гілка [`computational-technologies`](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies) містить тільки матеріали цього предмета.

## Роботи

| № | Тема | Технології | Проєкт |
| --- | --- | --- | --- |
| 01 | Swarm Intelligence | C#, ASP.NET Core 8, HTML, CSS, JavaScript | [01-swarm-intelligence](01-swarm-intelligence/) |
| 02 | Genetic Game Strategies | C#, ASP.NET Core 8, HTML, CSS, JavaScript | [02-genetic-game-strategies](02-genetic-game-strategies/) |
| 03 | Ant Colony Pavilion Planning | C#, ASP.NET Core 8, HTML, CSS, JavaScript, SVG | [03-ant-colony-pavilion](03-ant-colony-pavilion/) |

## Модульні роботи

| № | Тема | Технології | Проєкт |
| --- | --- | --- | --- |
| М01 | Bee Production Optimization — варіант 9 | C#, ASP.NET Core 8, консоль, HTML, JavaScript, SVG | [module-01-bee-production](module-01-bee-production/) |

Модуль №1 містить консольну та [вебреалізацію на платформі](https://masters-hub-nikruto.vercel.app/#/apps/module-01-bee-production) бджолиного алгоритму для максимізації навчальної функції виробничого прибутку. Обидві використовують спільне C# ядро. Запуск і відтворення експериментів описано в README проєкту. Оформлені Word-звіти зберігаються окремо від коду.

## Запуск роботи 01

Потрібні .NET SDK 8 або новіший сумісний SDK та ASP.NET Core Runtime 8. Запустіть із кореня репозиторію:

```bash
dotnet run --project 01-swarm-intelligence/src/SwarmTimetable/SwarmTimetable.csproj --urls http://localhost:5055
```

Відкрийте [http://localhost:5055](http://localhost:5055). Докладний опис міститься в [README роботи 01](01-swarm-intelligence/README.md).

## Запуск роботи 02

Потрібні ті самі .NET SDK 8 та ASP.NET Core Runtime 8:

```bash
dotnet run --project 02-genetic-game-strategies/src/GeneticArena/GeneticArena.csproj --urls http://localhost:5056
```

Відкрийте [http://localhost:5056](http://localhost:5056) або [застосунок у порталі](https://masters-hub-nikruto.vercel.app/#/apps/02-genetic-game-strategies). Умова варіанта 9, модель гри, параметри, алгоритми й тести описані в [README роботи 02](02-genetic-game-strategies/README.md).

## Запуск роботи 03

Потрібні .NET SDK 8 та ASP.NET Core Runtime 8:

```bash
dotnet run --project 03-ant-colony-pavilion/src/PavilionPlanner/PavilionPlanner.csproj --urls http://localhost:5057
```

Відкрийте [http://localhost:5057](http://localhost:5057) або [застосунок у порталі](https://masters-hub-nikruto.vercel.app/#/apps/03-ant-colony-pavilion). Порівнюються Ant System та Max–Min Ant System для послідовних переміщень пересувного торгового обладнання у павільйоні. Модель варіанта 9, пам’ять, параметри й перевірки описані в [README роботи 03](03-ant-colony-pavilion/README.md).

## Додавання робіт

Зберігайте кожну надану або виконану роботу в окремій папці `NN-short-english-topic` з власним README, повним вихідним кодом та наявними результатами. Після перевірки запуску додайте рядок до таблиці вище та створіть змістовний Git-коміт. Не додавайте майбутні роботи наперед і не об'єднуйте цю гілку з гілками інших предметів.

[Загальна навігація та правила репозиторію](https://github.com/Nikruto-1/University-Projects/tree/main)
