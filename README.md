# University Projects

Репозиторій виконаних університетських практичних завдань, програм і вебзастосунків. Кожен предмет має окрему незалежну Git-гілку, а кожна робота — власну папку з вихідним кодом та інструкцією запуску.

У репозиторії зберігаємо вихідний код, README, потрібні для запуску дані та скріншоти. Звіти та документи Word не додаємо.

## Навчальний портал

[Master’s Hub · Магістратура](https://masters-hub-nikruto.savory-spool-7081.chatgpt.site) — головна сторінка з дашбордом, сторінками предметів і каталогом виконаних робіт. Англійська мова використовується за замовчуванням; доступний перемикач EN / UK зі збереженням вибору.

## Предмети

| Предмет | Гілка | Додані роботи |
| --- | --- | --- |
| Обчислювальні технології | [`computational-technologies`](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies) | [01 — Swarm Intelligence](https://github.com/Nikruto-1/University-Projects/tree/computational-technologies/01-swarm-intelligence) |
| Алгоритми та технології побудови рекомендаційних систем | [`recommendation-systems`](https://github.com/Nikruto-1/University-Projects/tree/recommendation-systems) | Матеріали ще не додано |
| Методи та інформаційні технології обробки великих даних | [`big-data-processing`](https://github.com/Nikruto-1/University-Projects/tree/big-data-processing) | Матеріали ще не додано |

Гілка `main` містить загальну інформацію й навігацію. Вихідний код робіт розміщується тільки у відповідних предметних гілках; об'єднувати ці гілки з `main` або між собою не потрібно.

## Технології

У першому проєкті використано C#, ASP.NET Core 8, HTML, CSS та JavaScript. Сервер реалізує дискретні алгоритми Particle Swarm Optimization (PSO), Artificial Bee Colony (ABC) і Cuckoo Search для оптимізації університетського розкладу. Клієнт і сервер зберігаються разом та запускаються локально одним застосунком ASP.NET Core. Node.js, npm і зовнішні NuGet-пакети для цього проєкту не потрібні.

Технології наступних робіт зазначатимуться в їхніх README після додавання готових реалізацій.

## Клонування та перший запуск

Потрібні Git, .NET SDK 8 або новіший сумісний SDK і встановлений ASP.NET Core Runtime 8. Новіший SDK сам по собі не гарантує наявності середовища виконання версії 8.

```bash
git clone https://github.com/Nikruto-1/University-Projects.git
cd University-Projects
git switch computational-technologies
cd 01-swarm-intelligence
dotnet run --project src/SwarmTimetable/SwarmTimetable.csproj --urls http://localhost:5055
```

Відкрийте [http://localhost:5055](http://localhost:5055). Детальна інструкція, параметри API, скріншоти та опис алгоритмів доступні в [README проєкту](https://github.com/Nikruto-1/University-Projects/blob/computational-technologies/01-swarm-intelligence/README.md).

## Як додати наступну роботу

1. Завершіть поточні зміни або збережіть їх окремим комітом, потім перейдіть до гілки потрібного предмета.
2. Створіть папку за шаблоном `NN-short-english-topic`, де `NN` — номер роботи, а решта назви стисло описує її тему англійською. Додавайте папку тільки для фактично наданої або виконаної роботи.
3. Розмістіть повний вихідний код у `src/`, а скріншоти та необхідні демонстраційні дані — у `assets/`. Додайте окремий `README.md` із номером, темою, описом, технологіями, функціями, алгоритмами й командами запуску.
4. Додайте один рядок до таблиці робіт у README предметної гілки. Перевірте `.gitignore`, щоб не включити збірки, тимчасові файли, паролі чи токени.
5. Перевірте локальний запуск, перегляньте `git diff` і створіть коміт у тій самій предметній гілці.

Приклад послідовності для предмета «Обчислювальні технології»; `NN-short-english-topic` і текст коміту потрібно замінити даними фактичної роботи:

```bash
git switch computational-technologies
git pull --ff-only
git status --short
git add README.md NN-short-english-topic
git diff --cached
git commit -m "feat: add completed topic implementation"
git push origin computational-technologies
```

Не використовуйте `Laboratory`, `Lab`, `Лабораторна` або `Лаба` у назвах папок, проєктів чи застосунків. Для нової роботи не потрібно змінювати загальну організацію репозиторію. README у `main` оновлюється окремим комітом лише тоді, коли змінюється загальна інформація або навігація.
