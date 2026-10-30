# University Projects

Колекція навчальних проєктів магістратури: алгоритми оптимізації, обчислювальний інтелект, рекомендаційні системи та обробка великих даних. Для кожної дисципліни використовується окрема Git-гілка, а для кожної завершеної роботи — окрема папка з вихідним кодом та документацією.

> **Навігація:** гілка `main` містить огляд репозиторію. Код робіт розміщено у предметних гілках, які не потрібно зливати з `main` або одна з одною.

## Навчальний портал

**[Master's Hub](https://masters-hub-nikruto.vercel.app)** — портал з переліком дисциплін і робіт, онлайн-демонстраціями та перемиканням мов EN / UK.

## Дисципліни та гілки

| Дисципліна | Гілка | Стан |
| --- | --- | --- |
| Обчислювальні технології | [`computational-technologies`](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies) | 3 практичні роботи + 1 модульна |
| Алгоритми та технології побудови рекомендаційних систем | [`recommendation-systems`](https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems) | Окрема гілка, роботи ще не додані |
| Методи та інформаційні технології обробки великих даних | [`big-data-processing`](https://github.com/Nikruto-1/University-Projects/tree/big-data-processing) | Окрема гілка, роботи ще не додані |

## Реалізовані проєкти

Усі наведені роботи розміщено в гілці [`computational-technologies`](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies).

| № | Проєкт | Призначення | Перегляд |
| --- | --- | --- | --- |
| 01 | [Swarm Intelligence](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/01-swarm-intelligence) | Оптимізація університетського розкладу методами PSO, ABC та Cuckoo Search | [Онлайн](https://masters-hub-nikruto.vercel.app/#/apps/01-swarm-intelligence) |
| 02 | [Genetic Game Strategies](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/02-genetic-game-strategies) | Дослідження генетичних алгоритмів та ігрових стратегій | [Онлайн](https://masters-hub-nikruto.vercel.app/#/apps/02-genetic-game-strategies) |
| 03 | [Ant Colony Pavilion Planning](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/03-ant-colony-pavilion) | Оптимізація маршруту пересувного торгового обладнання за допомогою Ant System і Max–Min Ant System | [Онлайн](https://masters-hub-nikruto.vercel.app/#/apps/03-ant-colony-pavilion) |
| М01 | [Bee Production Optimization](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/module-01-bee-production) | Консольна реалізація Artificial Bee Colony для навчальної задачі максимізації прибутку; модуль з обчислювального інтелекту | [README](https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/module-01-bee-production/README.md) |

У кожній папці є власний `README.md` з описом постановки задачі, реалізації, параметрів та доступних перевірок.

## Технології та методи

- **Мови:** C#, JavaScript, HTML, CSS.
- **Платформа:** .NET 8, ASP.NET Core 8 (для вебзастосунків).
- **Візуалізація й обмін даними:** SVG, JSON, CSV — залежно від проєкту.
- **Алгоритми:** Particle Swarm Optimization (PSO), Artificial Bee Colony (ABC), Cuckoo Search, генетичні алгоритми, Ant System (AS), Max–Min Ant System (MMAS).
- **Тестування:** перевірки й експерименти описані в README відповідних робіт.

Вебпроєкти мають власні ASP.NET Core API та клієнтські інтерфейси. Модульна робота з бджолиним алгоритмом є окремою консольною програмою.

## Локальний запуск

Для клонування приватного репозиторію потрібен авторизований доступ до нього в GitHub. Встановіть Git і **.NET SDK 8**. Для вебзастосунків також потрібен **ASP.NET Core Runtime 8** (входить до SDK 8; тільки новіший SDK не гарантує наявність Runtime 8).

```bash
git clone https://github.com/Nikruto-1/University-Projects.git
cd University-Projects
git switch computational-technologies
```

Запускайте потрібну роботу з кореня репозиторію:

**01 — Swarm Intelligence**
```bash
dotnet run --project 01-swarm-intelligence/src/SwarmTimetable/SwarmTimetable.csproj --urls http://localhost:5055
```
Вебінтерфейс: http://localhost:5055

**02 — Genetic Game Strategies**
```bash
dotnet run --project 02-genetic-game-strategies/src/GeneticArena/GeneticArena.csproj --urls http://localhost:5056
```
Вебінтерфейс: http://localhost:5056

**03 — Ant Colony Pavilion Planning**
```bash
dotnet run --project 03-ant-colony-pavilion/src/PavilionPlanner/PavilionPlanner.csproj --urls http://localhost:5057
```
Вебінтерфейс: http://localhost:5057

**М01 — Bee Production Optimization**
```bash
dotnet run --project module-01-bee-production/src/BeeProduction -c Release -- run
```

Для довідки або самоперевірки модульної програми:

```bash
dotnet run --project module-01-bee-production/src/BeeProduction -c Release -- --help
dotnet run --project module-01-bee-production/src/BeeProduction -c Release -- selftest
```

Деталі запуску, API, параметри алгоритмів і результати експериментів наведено у документації кожного проєкту.

## Організація репозиторію

```text
main
├── README.md
├── .gitignore
└── .gitattributes

computational-technologies
├── README.md
├── 01-swarm-intelligence/
├── 02-genetic-game-strategies/
├── 03-ant-colony-pavilion/
└── module-01-bee-production/

recommendation-systems
└── README.md

big-data-processing
└── README.md
```

Це **окремі гілки**, а не папки всередині `main`.

## Додавання наступних робіт

1. Перейдіть до гілки відповідної дисципліни та синхронізуйте її з віддаленою.
2. Створіть окрему папку `NN-short-english-topic` для фактично виконаної роботи.
3. Додайте вихідний код у `src/`, потрібні матеріали у `assets/` та власний `README.md` із завданням, технологіями, алгоритмами й командами запуску.
4. Перевірте роботу застосунку, за потреби додайте тести та оновіть таблицю в README предметної гілки.
5. Перегляньте зміни й створіть коміт у предметній гілці. `main` оновлюється окремо, коли змінюється загальна навігація.

Не додавайте `bin/`, `obj/`, тимчасові файли, паролі, токени та оформлені Word-звіти. У назвах папок і проєктів використовуйте змістовні назви тем без слів `Lab`, `Laboratory`, `Лаба` або `Лабораторна`.

---

**Автор:** [Mykola Kosmachevskyi](https://github.com/Nikruto-1)  
**Призначення:** навчальні й дослідницькі проєкти магістратури.
