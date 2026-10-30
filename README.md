# University Projects

Колекція навчальних проєктів магістратури: алгоритми оптимізації, обчислювальний інтелект, рекомендаційні системи та обробка великих даних. Для кожної дисципліни використовується окрема Git-гілка, а для кожної завершеної роботи — окрема папка з вихідним кодом та документацією.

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

Кожен проєкт має окрему документацію з описом завдання, алгоритмів і результатів.

## Технології та методи

- **Мови:** C#, JavaScript, HTML, CSS.
- **Платформа:** .NET 8, ASP.NET Core 8 (для вебзастосунків).
- **Візуалізація й обмін даними:** SVG, JSON, CSV — залежно від проєкту.
- **Алгоритми:** Particle Swarm Optimization (PSO), Artificial Bee Colony (ABC), Cuckoo Search, генетичні алгоритми, Ant System (AS), Max–Min Ant System (MMAS).
- **Тестування:** перевірки й експерименти описані в README відповідних робіт.

Вебпроєкти мають власні ASP.NET Core API та клієнтські інтерфейси. Модульна робота з бджолиним алгоритмом є окремою консольною програмою.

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

Кожна дисципліна представлена окремою гілкою репозиторію.

---

**Автор:** [Mykola Kosmachevskyi](https://github.com/Nikruto-1)  
**Призначення:** навчальні й дослідницькі проєкти магістратури.
