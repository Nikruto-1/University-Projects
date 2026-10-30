'use strict';

(() => {
  const $ = id => document.getElementById(id);
  const strings = {
    skip: ['Skip to experiment', 'Перейти до експерименту'],
    brandSub: ['ARTIFICIAL BEE COLONY', 'ШТУЧНА БДЖОЛИНА КОЛОНІЯ'],
    workLabel: ['MODULE 1 · VARIANT 9', 'МОДУЛЬ 1 · ВАРІАНТ 9'],
    eyebrow: ['COMPUTATIONAL INTELLIGENCE / MODULE 1', 'ОБЧИСЛЮВАЛЬНИЙ ІНТЕЛЕКТ / МОДУЛЬ 1'],
    heroTitle: ['Let the colony find the profit.', 'Нехай рій знайде максимум прибутку.'],
    heroCopy: ['Explore how resources and equipment hours shape production profit. Follow a C# bee colony, then measure its accuracy and execution time.', 'Дослідіть вплив ресурсів і часу роботи обладнання на прибуток. Простежте пошук бджолиної колонії на C# та виміряйте точність і час виконання.'],
    heroNote: ['Employed bees. Onlookers. Scouts. One shared search.', 'Працівниці. Спостерігачки. Розвідниці. Спільний пошук.'],
    assignment: ['THE ASSIGNMENT', 'УМОВА ЗАВДАННЯ'],
    taskTitle: ['Optimize a production process with a bee colony.', 'Оптимізувати виробничий процес бджолиним роєм.'],
    taskBrief: ['Maximize a profit function of resource use and equipment time. Model three bee roles, follow convergence, and compare execution time across iteration budgets.', 'Максимізувати прибуток залежно від ресурсів і часу роботи обладнання. Змоделювати три ролі бджіл, простежити збіжність та порівняти час за різної кількості ітерацій.'],
    exactAssignment: ['Original task · Ukrainian, verbatim', 'Повна умова · дослівний оригінал'],
    tabRun: ['Run the colony', 'Запуск колонії'], tabExperiments: ['Experiments', 'Експерименти'], tabTheory: ['Model & theory', 'Модель і теорія'],
    configure: ['SET THE SEARCH RULES', 'НАЛАШТУВАННЯ ПОШУКУ'], parameters: ['Search parameters', 'Параметри пошуку'],
    sources: ['Food sources, N', 'Джерела їжі, N'], iterations: ['Cycles', 'Цикли'], limit: ['Abandonment limit', 'Поріг покидання'], seed: ['Random seed', 'Зерно генератора'],
    production: ['PRODUCTION BOUNDS', 'МЕЖІ ВИРОБНИЦТВА'], resourceMax: ['Resource cap, R', 'Ліміт ресурсів, R'], hoursMax: ['Hours cap, T', 'Ліміт годин, T'], fixedCost: ['Fixed cost, C', 'Постійні витрати, C'],
    sourceNote: ['N employed bees and N onlookers search N food sources. An abandoned source triggers a scout replacement.', 'N працівниць і N спостерігачок досліджують N джерел їжі. Покинуте джерело замінює бджола-розвідниця.'],
    run: ['Run the colony', 'Запустити колонію'], seedNote: ['The same settings and seed reproduce the search. Measured server time varies between runs.', 'Однакові параметри й зерно відтворюють пошук. Виміряний час сервера може відрізнятися.'],
    landscapeEyebrow: ['TWO VARIABLES / ONE OBJECTIVE', 'ДВІ ЗМІННІ / ОДНА МЕТА'], landscape: ['The profit landscape', 'Поверхня прибутку'], bestEver: ['Best found', 'Найкраще знайдене'], reference: ['Analytical reference', 'Аналітичний еталон'], lowHigh: ['Lower → higher profit', 'Менший → більший прибуток'],
    bestProfit: ['Best profit', 'Найкращий прибуток'], profitUnit: ['Conditional monetary units', 'Умовні грошові одиниці'], bestCoordinates: ['Resources / hours', 'Ресурси / години'], positionUnit: ['r units / t hours', 'r одиниць / t годин'], gap: ['Absolute gap', 'Абсолютне відхилення'], gapNote: ['Compared with analytical maximum', 'Від аналітичного максимуму'], executionTime: ['Execution time', 'Час виконання'], timeNote: ['C# optimizer only; excludes HTTP', 'Лише оптимізатор C#, без HTTP'], evaluations: ['Profit evaluations', 'Обчислення прибутку'], scoutNote: ['Scout replacements included', 'З урахуванням розвідниць'], initialProfit: ['Initial best profit', 'Початковий найкращий'], initialNote: ['Before the first cycle', 'До першого циклу'],
    convergenceEyebrow: ['FOLLOW THE SEARCH', 'СПОСТЕРІГАЙТЕ ЗА ПОШУКОМ'], convergence: ['Best and mean profit by cycle', 'Найкращий і середній прибуток за циклами'], moreIsBetter: ['Higher is better', 'Більше — краще'], populationMean: ['Current population mean', 'Середнє поточної популяції'],
    convergenceNote: ['Cycle 0 is the initialized population. The best solution is retained separately; scouts can lower the current population mean.', 'Цикл 0 — початкова популяція. Найкращий розв’язок зберігається окремо; розвідниці можуть знижувати середнє поточної популяції.'],
    historyEyebrow: ['INSPECT THE EVIDENCE', 'ДОСЛІДІТЬ РЕЗУЛЬТАТИ'], history: ['Cycle history', 'Історія циклів'], selectedCycle: ['Selected cycle', 'Обраний цикл'], cycle: ['Cycle', 'Цикл'], scouts: ['Scouts', 'Розвідниці'], previousCycle: ['Previous cycle', 'Попередній цикл'], nextCycle: ['Next cycle', 'Наступний цикл'],
    historyNote: ['The table shows the selected cycle and its neighbours. Export CSV for every cycle, with the run settings and final metrics.', 'Таблиця показує обраний цикл та сусідні. CSV містить усі цикли, параметри запуску й підсумкові показники.'],
    experimentsEyebrow: ['RESOURCE CAPS × CYCLE BUDGETS × SEEDS', 'ЛІМІТИ РЕСУРСІВ × КІЛЬКІСТЬ ЦИКЛІВ × ЗЕРНА'], experimentsTitle: ['Compare repeated experiments.', 'Порівняйте серії експериментів.'], experimentsIntro: ['Every resource cap and cycle budget gets independent runs with consecutive seeds. Compare mean quality, spread and measured time.', 'Кожна пара ліміту ресурсів і кількості циклів має незалежні запуски з послідовними зернами. Порівняйте середню якість, розкид і виміряний час.'],
    caps: ['Resource caps, R', 'Ліміти ресурсів, R'], capsHint: ['1–4 comma-separated values, 10–1 000', '1–4 значення через кому, 10–1 000'], cycleBudgets: ['Cycle budgets', 'Кількість циклів'], cyclesHint: ['1–5 integers, 1–1 000', '1–5 цілих, 1–1 000'], repeats: ['Repeats per group', 'Повторів на групу'], seedStart: ['First seed', 'Початкове зерно'], compare: ['Run experiments', 'Виконати експерименти'], repeatStats: ['REPEATED RUNS / EVERY GROUP', 'ПОВТОРНІ ЗАПУСКИ / УСІ ГРУПИ'], comparisonResults: ['Quality and execution time', 'Якість і час виконання'], cyclesShort: ['Cycles', 'Цикли'], meanSd: ['Mean profit ± SD', 'Середній прибуток ± SD'], bestWorst: ['Best / worst', 'Найкращий / найгірший'], meanGap: ['Mean gap', 'Середнє відхилення'], relativeGap: ['Gap, %', 'Відхилення, %'], meanTime: ['Mean time, ms', 'Середній час, мс'], qualityEyebrow: ['ACCURACY', 'ТОЧНІСТЬ'], qualityChart: ['Mean absolute gap by cycle budget', 'Середнє абсолютне відхилення за циклами'], timeEyebrow: ['COST OF SEARCH', 'ВАРТІСТЬ ПОШУКУ'], timeChart: ['Mean execution time by cycle budget', 'Середній час виконання за циклами'],
    experimentExportNote: ['JSON includes all individual runs and their histories. CSV exports contain every run or every summary group.', 'JSON містить усі окремі запуски та їхню історію. CSV містять кожний запуск або кожну підсумкову групу.'], runsCsv: ['Runs CSV ↓', 'Запуски CSV ↓'], summaryCsv: ['Summary CSV ↓', 'Підсумки CSV ↓'],
    statisticsNote: ['SD is the sample standard deviation of profit (0 for one repeat). Tiny timings are sensitive to server load. The analytical reference is computed outside the optimizer timer and does not guide the search. A displayed zero gap is subject to floating-point precision.', 'SD — вибіркове стандартне відхилення прибутку (0 для одного повтору). Малі часові виміри чутливі до навантаження сервера. Аналітичний еталон обчислюється поза таймером і не керує пошуком. Нульове відхилення на екрані обмежене точністю обчислень.'],
    modelEyebrow: ['THE PRACTICAL MODEL / VARIANT 9', 'ПРАКТИЧНА МОДЕЛЬ / ВАРІАНТ 9'], modelTitle: ['A transparent production model.', 'Зрозуміла виробнича модель.'],
    modelAssumptions: ['This is an assumed educational response-surface model. The coefficients were chosen for the demonstration; they were not supplied in the assignment. Resources and profit use conditional units; t is equipment operating time in hours.', 'Це прийнята навчальна модель поверхні відгуку. Коефіцієнти обрано для демонстрації, а не надано в умові. Ресурси й прибуток — в умовних одиницях; t — час роботи обладнання в годинах.'],
    modelBounds: ['Search bounds: r ∈ [10, R], t ∈ [1, T]. Defaults: R = 100, T = 16, C = 100. The positive interaction term models joint resource–time benefit; quadratic costs model diminishing returns. No additional capacity constraints are assumed.', 'Межі пошуку: r ∈ [10, R], t ∈ [1, T]. Типові значення: R = 100, T = 16, C = 100. Додатний перехресний член моделює спільний ефект ресурсів і часу; квадратичні витрати — спадну віддачу. Додаткових обмежень потужності не задано.'],
    referenceExplanation: ['The Hessian is negative definite (determinant 1.44), so the model is strictly concave. An independent analytical reference checks the stationary point and constrained edges. The unrestricted stationary point is r = 66.6667, t = 8.3333; the default reference profit is 400.', 'Матриця Гессе від’ємно визначена (визначник 1,44), тому модель строго увігнута. Незалежний аналітичний еталон перевіряє стаціонарну точку та межі області. Стаціонарна точка без обмежень: r = 66,6667, t = 8,3333; типовий еталонний прибуток — 400.'],
    algorithmTitle: ['How the colony searches', 'Як шукає колонія'],
    algorithmExplanation: ['Each food source is a feasible (r,t) pair. An employed bee changes one coordinate using a distinct neighbour and a random factor φ ∈ [−1,1]. A greedy comparison keeps an improvement. Onlookers select sources with positive profit-derived fitness weights. A source that reaches the failed-visit limit is replaced by a scout; the best-ever solution remains archived.', 'Джерело їжі — допустима пара (r,t). Працівниця змінює одну координату за допомогою іншого джерела й випадкового множника φ ∈ [−1,1]. Жадібний відбір зберігає покращення. Спостерігачки обирають джерела за додатними вагами пристосованості на основі прибутку. Після досягнення порогу невдалих відвідувань джерело замінює розвідниця; найкращий за весь час розв’язок зберігається.'],
    implementationNote: ['The browser displays results from the original C# Artificial Bee Colony implementation. It does not run a substitute optimizer. Seeds use the implementation’s explicit SplitMix64 generator; reported evaluations include initial sources, visits and scouts.', 'Браузер відображає результати оригінальної реалізації штучної бджолиної колонії на C#. Пошук виконується сервером. Реалізація використовує явний генератор SplitMix64; лічильник обчислень включає початкові джерела, відвідування та розвідниць.'],
    theoryEyebrow: ['THEORETICAL QUESTIONS / 9 · 24 · 39 · 54', 'ТЕОРЕТИЧНІ ПИТАННЯ / 9 · 24 · 39 · 54'], theoryTitle: ['Four concise answers.', 'Чотири короткі відповіді.'], theoryNote: ['ACO and boosting below answer the theoretical questions. The practical algorithm above is Artificial Bee Colony.', 'Мурашині алгоритми та бустинг нижче стосуються теоретичних питань. Практичний алгоритм — штучна бджолина колонія.'],
    authorCredit: ['Created by Mykola Kosmachevskyi', 'Виконав Микола Космачевський'], hoursHint: ['1–100 h', '1–100 год'],
    footer: ['Module 1 · Variant 9 · Computational intelligence', 'Модуль 1 · Варіант 9 · Обчислювальний інтелект'],
    ready: ['Ready. Configure the colony and run your first experiment.', 'Готово. Налаштуйте колонію та виконайте перший запуск.'], awaitRun: ['Run required', 'Очікується запуск'], complete: ['Run complete', 'Запуск завершено'], staleRun: ['Settings changed. Run the colony to refresh the results.', 'Параметри змінено. Запустіть колонію для нових результатів.'], staleCompare: ['Experiment settings changed. Run the experiments again.', 'Параметри серії змінено. Виконайте експерименти знову.'], running: ['The C# colony is searching…', 'Колонія C# виконує пошук…'], comparing: ['Running the C# experiment series…', 'Виконується серія експериментів C#…'], runDone: ['Search complete. Inspect the landscape and cycle history.', 'Пошук завершено. Перегляньте поверхню та історію циклів.'], compareDone: ['Experiment series complete. Every group is shown below.', 'Серію завершено. Нижче показано всі групи.'], runEmpty: ['Run the colony to see the search results.', 'Запустіть колонію, щоб побачити результати пошуку.'], compareEmpty: ['Run the experiments to compare results.', 'Виконайте експерименти для порівняння результатів.'], landscapeEmpty: ['Run the colony to explore its profit landscape.', 'Запустіть колонію, щоб дослідити поверхню прибутку.'], resourceAxis: ['Resources, r', 'Ресурси, r'], hoursAxis: ['Equipment hours, t', 'Години роботи, t'], profit: ['Profit', 'Прибуток'], ms: ['ms', 'мс'], referenceValue: ['Reference profit', 'Еталонний прибуток'], question: ['QUESTION', 'ПИТАННЯ'],
    budget: ['{runs} / 120 runs · {work} / 500,000 work units (N × cycles × repeats)', '{runs} / 120 запусків · {work} / 500 000 одиниць роботи (N × цикли × повтори)'],
    invalidList: ['Enter unique comma-separated values in the shown range.', 'Введіть унікальні значення через кому в зазначених межах.'], tooManyCaps: ['Use 1–4 resource caps.', 'Задайте від 1 до 4 лімітів ресурсів.'], tooManyCycles: ['Use 1–5 cycle budgets.', 'Задайте від 1 до 5 значень кількості циклів.'], tooManyRuns: ['The series must contain at most 120 runs.', 'Серія має містити не більше 120 запусків.'], tooMuchWork: ['The series exceeds 500,000 work units. Reduce the budgets, sources or repeats.', 'Серія перевищує 500 000 одиниць роботи. Зменшіть цикли, джерела або повтори.'], invalidSeedRange: ['The consecutive seeds must not exceed 1,000,000,000.', 'Послідовні зерна не повинні перевищувати 1 000 000 000.'], failed: ['The request could not be completed.', 'Не вдалося виконати запит.'], networkError: ['Cannot reach the C# server. Check the connection and try again.', 'Немає зв’язку із сервером C#. Перевірте з’єднання та повторіть.'], invalidResponse: ['The server returned an unexpected response.', 'Сервер повернув неочікувану відповідь.'], noRelative: ['Undefined near zero reference profit', 'Не визначено для еталонного прибутку поблизу нуля'],
    scoutsCount: ['{count} scout replacements', 'Замін розвідницями: {count}'], lastImprovement: ['Last improvement: cycle {cycle}', 'Останнє покращення: цикл {cycle}'], runSettings: ['N = {n} · cycles = {cycles} · limit = {limit} · seed = {seed} · r ∈ [10, {r}] · t ∈ [1, {t}] · C = {c}', 'N = {n} · цикли = {cycles} · поріг = {limit} · зерно = {seed} · r ∈ [10, {r}] · t ∈ [1, {t}] · C = {c}'], compareSettings: ['{runs} runs · {groups} groups · seeds {first}–{last} · N = {n} · T = {t} · C = {c} · {runtime}', '{runs} запусків · {groups} груп · зерна {first}–{last} · N = {n} · T = {t} · C = {c} · {runtime}']
  };
  const theory = [
    {number:9, title:['Specifics of applying ant algorithms to computational intelligence','Специфіка застосування мурашиних алгоритмів для вирішення задач ОІ'], paragraphs:[['Ant Colony Optimization (ACO) is a population of stochastic solution builders. Ants combine problem-specific heuristic information with a shared pheromone model. Indirect communication through that model reinforces useful components of previous solutions.','Мурашині алгоритми (ACO) — популяційні стохастичні методи побудови розв’язків. Мурахи поєднують предметну евристику зі спільною моделлю феромону. Опосередкований обмін через цю модель підсилює корисні компоненти попередніх розв’язків.'],['The method fits discrete routing, assignment and scheduling tasks. Define a construction graph, feasible moves and an objective. Evaporation helps exploration; excessive reinforcement can cause stagnation. Evaluate repeated seeds, quality, spread and time: a good finite run alone does not prove global optimality.','Метод природний для дискретних задач маршрутизації, призначення й розкладів. Потрібно визначити граф побудови, допустимі переходи та критерій якості. Випаровування підтримує дослідження; надмірне підкріплення спричиняє стагнацію. Оцінюють різні зерна, якість, розкид і час: вдалий скінченний запуск не доводить глобальної оптимальності.']], links:[['Dorigo et al., 1996','https://doi.org/10.1109/3477.484436'],['Dorigo & Blum, 2005','https://doi.org/10.1016/j.tcs.2005.05.020']]},
    {number:24,title:['Evolutionary programming in control problems','Особливості використання еволюційного програмування в задачах управління'],paragraphs:[['Evolutionary programming mutates and selects candidate controllers. Historically, candidates were finite-state machines; numerical formulations can instead evolve controller or policy parameters. Mutation and selection are central; crossover is not a mandatory EP operator.','Еволюційне програмування змінює мутаціями та відбирає кандидатні регулятори. Історично особинами були кінцеві автомати; числова постановка може оптимізувати параметри регулятора або політики. Основні оператори — мутація та відбір; схрещування не є обов’язковим для EP.'],['Evaluate a controller over complete simulated trajectories: tracking error, control effort, constraints and robustness to disturbances. Compare several scenarios and independent seeds. Simulation quality and fitness design matter; good simulated performance does not establish closed-loop stability without a separate analysis.','Регулятор оцінюють за повними змодельованими траєкторіями: похибкою стеження, витратами керування, обмеженнями та стійкістю до збурень. Порівнюють різні сценарії й незалежні зерна. Якість симуляції та критерію важливі; добрий результат моделювання не доводить стійкості замкненої системи без окремого аналізу.']],formula:'uₖ = πθ(xₖ); J(θ) = Σₖ [eₖ² + λuₖ²] + penalties',links:[['Fogel et al., 1966','https://onlinelibrary.wiley.com/doi/10.1002/bs.3830110403'],['Fogel, 1994','https://doi.org/10.1016/0898-1221(94)90100-7']]},
    {number:39,title:['ACO for routing: pheromones and heuristics','Що таке мурашиний алгоритм (ACO) для задач маршрутизації? Опишіть роль феромонів і евристики.'],paragraphs:[['Each ant constructs a feasible route, choosing only among allowed next stops. Pheromone τ records previous search experience; the heuristic η is often inverse distance. The exponents α and β control their relative influence, and the scores are normalized over feasible choices.','Кожна мураха будує допустимий маршрут, обираючи лише дозволені наступні пункти. Феромон τ зберігає досвід пошуку, а евристика η часто дорівнює оберненій відстані. Степені α і β визначають їхній вплив; оцінки нормують за допустимими переходами.'],['In Ant System, evaporation scales existing pheromone by (1 − ρ), then route edges receive deposits such as Q/L. Shorter routes receive more reinforcement. The method balances learned preference and exploration; capacity or time-window constraints must be incorporated explicitly.','В Ant System випаровування множить наявний феромон на (1 − ρ), після чого ребра маршрутів отримують внески на кшталт Q/L. Коротші маршрути підкріплюються сильніше. Метод узгоджує накопичені переваги й дослідження; місткість і часові вікна потрібно враховувати явно.']],formula:'pᵢⱼ = τᵢⱼ^α ηᵢⱼ^β / Σₗ∈allowed τᵢₗ^α ηᵢₗ^β; ηᵢⱼ = 1/dᵢⱼ',links:[['Dorigo et al., 1996','https://doi.org/10.1109/3477.484436'],['Dorigo, Scholarpedia','https://www.scholarpedia.org/article/Ant_colony_optimization']]},
    {number:54,title:['Gradient boosting and the iterative model update','Що таке градієнтний бустинг і як оновлюється модель на кожній ітерації?'],paragraphs:[['Gradient boosting builds an additive predictor sequentially. At step m, fit a weak learner hₘ to the negative gradient of the loss at the current predictions. Add a scaled contribution to the existing model; earlier learners remain in the ensemble.','Градієнтний бустинг послідовно будує адитивний прогноз. На кроці m слабкий учень hₘ наближає від’ємний градієнт втрат у поточних прогнозах. До попередньої моделі додається масштабований внесок; попередні учні залишаються в ансамблі.'],['For squared loss the negative gradient is y − F(x), so the next tree fits residuals. This is a special case; other losses have different pseudoresiduals. Learning rate, tree complexity and validation-based early stopping control model complexity. Lower training loss alone does not guarantee better test predictions.','Для квадратичних втрат від’ємний градієнт — y − F(x), тож наступне дерево навчається на залишках. Це окремий випадок; інші втрати мають інші псевдозалишки. Швидкість навчання, складність дерев і рання зупинка за валідацією керують складністю. Зниження навчальної похибки саме по собі не гарантує кращого тестового прогнозу.']],formula:'rᵢₘ = −∂L(yᵢ,F)/∂F; Fₘ(x) = Fₘ₋₁(x) + νγₘhₘ(x)',links:[['Friedman, 2001','https://doi.org/10.1214/aos/1013203451'],['scikit-learn documentation','https://scikit-learn.org/stable/modules/ensemble.html#gradient-boosted-trees']]}
  ];
  let lang = 'en';
  const queryLanguage = new URLSearchParams(location.search).get('lang');
  if (['en','uk'].includes(queryLanguage)) lang = queryLanguage;
  else try { const stored = localStorage.getItem('bee-production-language'); if (['en','uk'].includes(stored)) lang = stored; } catch { /* Storage can be disabled. */ }
  const state = {run:null, compare:null, busy:null, cycle:0, status:'ready', error:null};
  const t = (key, values = {}) => {
    const pair = strings[key];
    let result = pair ? pair[lang === 'uk' ? 1 : 0] : key;
    for (const [name, value] of Object.entries(values)) result = result.replaceAll(`{${name}}`, String(value));
    return result;
  };
  const tinyNumber = value => value !== 0 && Math.abs(value) < 1e-6;
  const scientificOptions = {notation:'scientific',maximumSignificantDigits:4};
  const fmt = (value, digits=3) => Number.isFinite(Number(value)) && value !== null ? new Intl.NumberFormat(lang==='uk'?'uk-UA':'en-GB',tinyNumber(Number(value))?scientificOptions:{maximumFractionDigits:digits}).format(Number(value)) : '—';
  const precise = value => Number.isFinite(value) ? new Intl.NumberFormat(lang==='uk'?'uk-UA':'en-GB',tinyNumber(value)?scientificOptions:{maximumSignificantDigits:5}).format(value) : '—';
  const esc = value => String(value).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  const empty = key => `<div class="chart-empty">${esc(t(key))}</div>`;

  function setLanguage(next) {
    lang = next;
    try { localStorage.setItem('bee-production-language', lang); } catch { /* Optional persistence. */ }
    document.documentElement.lang = lang;
    document.title = lang === 'uk' ? 'Бджолина колонія · Модуль 1 · Варіант 9' : 'Bee Production · Module 1 · Variant 9';
    document.querySelectorAll('[data-i18n]').forEach(node => { node.textContent = t(node.dataset.i18n); });
    document.querySelectorAll('[data-i18n-aria]').forEach(node => node.setAttribute('aria-label', t(node.dataset.i18nAria)));
    document.querySelectorAll('[data-lang]').forEach(node => node.setAttribute('aria-pressed', String(node.dataset.lang === lang)));
    document.querySelectorAll('#compareForm input').forEach(node => node.setCustomValidity(''));
    renderTheory(); renderRun(); renderComparison(); renderBudget(); renderStatus();
  }
  function renderTheory() {
    const i = lang === 'uk' ? 1 : 0;
    $('theoryCards').innerHTML = theory.map(q => `<article class="panel theory-card"><span class="question-number">${esc(t('question'))} ${q.number}</span><h3>${esc(q.title[i])}</h3>${q.paragraphs.map(p=>`<p>${esc(p[i])}</p>`).join('')}${q.formula?`<p class="theory-formula">${esc(q.formula)}</p>`:''}<div class="theory-sources">${q.links.map(([label,url])=>`<a href="${esc(url)}" target="_blank" rel="noopener noreferrer">${esc(label)} ↗</a>`).join('')}</div></article>`).join('');
  }
  function renderStatus() {
    $('liveStatus').textContent = t(state.busy === 'run' ? 'running' : state.busy === 'compare' ? 'comparing' : state.status);
    $('errorBanner').hidden = !state.error;
    $('errorBanner').textContent = state.error ? (state.error.key ? t(state.error.key) : state.error.message) : '';
  }
  function showError(error) {
    state.error = error.translationKey ? {key:error.translationKey} : {message:error.message || t('failed')};
    renderStatus(); $('errorBanner').scrollIntoView({block:'nearest',behavior:'smooth'});
  }
  function fail(key) { const error = new Error(t(key)); error.translationKey = key; return error; }
  function setBusy(kind) {
    state.busy = kind;
    document.querySelectorAll('#runForm input, #compareForm input, [data-submit]').forEach(node => node.disabled = Boolean(kind));
    $('runForm').setAttribute('aria-busy', String(kind === 'run'));
    $('compareForm').setAttribute('aria-busy', String(kind === 'compare'));
    renderStatus();
  }
  function showView(name) {
    document.querySelectorAll('[data-view]').forEach(node => { const active=node.dataset.view===name; node.classList.toggle('active',active); node.setAttribute('aria-pressed',String(active)); });
    document.querySelectorAll('.view').forEach(node => node.hidden = node.id !== `view-${name}`);
  }

  const number = id => Number($(id).value);
  function runSettings() { return {sources:number('sources'),iterations:number('iterations'),limit:number('limit'),seed:number('seed'),resourceMax:number('resourceMax'),hoursMax:number('hoursMax'),fixedCost:number('fixedCost')}; }
  function parseList(id, min, max, integer, length) {
    const raw = $(id).value.trim();
    const parts = raw.split(',').map(x => x.trim());
    const values = parts.map(Number);
    if (!raw || parts.some(x=>!x) || values.some(x=>!Number.isFinite(x)||x<min||x>max||(integer&&!Number.isInteger(x))) || new Set(values).size!==values.length) throw fail('invalidList');
    if (values.length > length) throw fail(id==='caps'?'tooManyCaps':'tooManyCycles');
    return values;
  }
  function compareSettings() {
    const settings = {caps:parseList('caps',10,1000,false,4),cycles:parseList('cycles',1,1000,true,5),repeats:number('repeats'),sources:number('compareSources'),limit:number('compareLimit'),seed:number('compareSeed'),hoursMax:number('compareHoursMax'),fixedCost:number('compareFixedCost')};
    if (settings.caps.length*settings.cycles.length*settings.repeats>120) throw fail('tooManyRuns');
    if (settings.caps.length*settings.cycles.reduce((a,b)=>a+b,0)*settings.sources*settings.repeats>500000) throw fail('tooMuchWork');
    if (settings.seed+settings.repeats-1>1000000000) throw fail('invalidSeedRange');
    return settings;
  }
  function renderBudget() {
    try {
      const caps = parseList('caps',10,1000,false,4), cycles = parseList('cycles',1,1000,true,5);
      const runs=caps.length*cycles.length*number('repeats'), work=caps.length*cycles.reduce((a,b)=>a+b,0)*number('compareSources')*number('repeats');
      $('experimentBudget').textContent = t('budget',{runs:fmt(runs,0),work:fmt(work,0)});
      $('experimentBudget').style.color = runs>120||work>500000 ? '#a05d34' : '';
    } catch { $('experimentBudget').textContent=t('invalidList'); $('experimentBudget').style.color='#a05d34'; }
  }
  async function post(path, payload) {
    let response;
    try { response = await fetch(path,{method:'POST',headers:{'Content-Type':'application/json','Accept':'application/json'},body:JSON.stringify(payload)}); } catch { throw fail('networkError'); }
    const raw = await response.text();
    let data;
    try { data = raw ? JSON.parse(raw) : null; } catch { throw fail('invalidResponse'); }
    if (!response.ok) {
      const message = typeof data?.error==='string'?data.error:typeof data?.detail==='string'?data.detail:typeof data?.title==='string'?data.title:t('failed');
      throw new Error(message);
    }
    return data;
  }
  function validRun(run) {
    return run && run.settings && run.best && run.initialBest && run.reference && Array.isArray(run.history) && run.history.length && ['resources','hours','profit'].every(k=>Number.isFinite(run.best[k])&&Number.isFinite(run.reference[k])) && run.history.every(row=>['cycle','bestProfit','meanProfit','bestResources','bestHours','scoutVisits','evaluations'].every(k=>Number.isFinite(row[k])));
  }
  async function runSubmit(event) {
    event.preventDefault(); if(state.busy) return;
    if (!$('runForm').reportValidity()) return;
    state.error=null; state.run=null; renderRun(); setBusy('run');
    try {
      const result=await post('api/run',runSettings());
      if(!validRun(result)) throw fail('invalidResponse');
      state.run=result; state.cycle=result.history.length-1; state.status='runDone'; renderRun();
    } catch(error) { state.status='ready'; showError(error); }
    finally { setBusy(null); }
  }
  async function compareSubmit(event) {
    event.preventDefault(); if(state.busy) return;
    if (!$('compareForm').reportValidity()) return;
    let payload;
    try { payload=compareSettings(); } catch(error) { showError(error); return; }
    state.error=null; state.compare=null; renderComparison(); setBusy('compare');
    try {
      const result=await post('api/compare',payload);
      if(!result || !Array.isArray(result.runs) || !result.runs.every(validRun) || !Array.isArray(result.summaries) || result.summaries.length!==payload.caps.length*payload.cycles.length) throw fail('invalidResponse');
      state.compare=result; state.status='compareDone'; renderComparison();
    } catch(error) { state.status='ready'; showError(error); }
    finally { setBusy(null); }
  }

  function svgStart(width,height,label) { return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${width} ${height}" role="img" aria-label="${esc(label)}"><title>${esc(label)}</title>`; }
  function text(x,y,value,extra='') { return `<text class="svg-text" x="${x}" y="${y}" font-size="11" fill="#7c8e7e" ${extra}>${esc(value)}</text>`; }
  function lineChart(series, options) {
    const width=720, height=290, pad={l:70,r:25,t:23,b:50};
    const points=series.flatMap(s=>s.points);
    if(!points.length) return empty('compareEmpty');
    const xValues=points.map(p=>p.x), yValues=points.map(p=>p.y);
    let xMin=Math.min(...xValues),xMax=Math.max(...xValues),yMin=Math.min(...yValues),yMax=Math.max(...yValues);
    if(xMin===xMax){xMin=Math.max(0,xMin-1);xMax+=1;}
    if(yMin===yMax){const gap=Math.max(1,Math.abs(yMin)*.05);yMin-=gap;yMax+=gap;}else{const gap=(yMax-yMin)*.08;yMin-=gap;yMax+=gap;}
    if(options.zero){yMin=0;yMax=Math.max(yMax,0.001);}
    const plotW=width-pad.l-pad.r,plotH=height-pad.t-pad.b;
    const x=v=>pad.l+(v-xMin)/(xMax-xMin)*plotW, y=v=>pad.t+(yMax-v)/(yMax-yMin)*plotH;
    let svg=svgStart(width,height,options.label);
    for(let i=0;i<=4;i++){
      const value=yMin+(yMax-yMin)*i/4, yy=y(value);
      svg+=`<line x1="${pad.l}" y1="${yy}" x2="${width-pad.r}" y2="${yy}" stroke="#e5ece2"/>`+text(pad.l-11,yy+4,precise(value),'text-anchor="end"');
    }
    const uniqueX=[...new Set(xValues)].sort((a,b)=>a-b);
    const ticks=uniqueX.length<=6?uniqueX:Array.from({length:6},(_,i)=>xMin+(xMax-xMin)*i/5);
    ticks.forEach(value=>{svg+=text(x(value),height-pad.b+20,fmt(value,0),'text-anchor="middle"');});
    svg+=text(width/2,height-9,t('iterations'),'text-anchor="middle"');
    svg+=text(pad.l,pad.t-10,options.yLabel);
    if(Number.isFinite(options.selectedX)) svg+=`<line x1="${x(options.selectedX)}" y1="${pad.t}" x2="${x(options.selectedX)}" y2="${height-pad.b}" stroke="#a8bdac" stroke-dasharray="4 4"/>`;
    series.forEach(s=>{
      const list=[...s.points].sort((a,b)=>a.x-b.x);
      svg+=`<polyline points="${list.map(p=>`${x(p.x).toFixed(2)},${y(p.y).toFixed(2)}`).join(' ')}" fill="none" stroke="${s.color}" stroke-width="2.5" stroke-linejoin="round"/>`;
      if(list.length<=15) list.forEach(p=>{svg+=`<circle cx="${x(p.x)}" cy="${y(p.y)}" r="3.5" fill="${s.color}"><title>${esc(s.name)} · ${p.x}: ${esc(precise(p.y))}</title></circle>`;});
    });
    svg+='</svg>';
    if(options.legend) svg+=`<div class="chart-legend">${series.map(s=>`<span><i style="background:${s.color}"></i>${esc(s.name)}</span>`).join('')}</div>`;
    return svg;
  }
  function landscape(run) {
    const settings=run.settings,width=720,height=350,pad={l:66,r:27,t:18,b:50};
    const plotW=width-pad.l-pad.r,plotH=height-pad.t-pad.b;
    const rMin=10,rMax=settings.resourceMax,tMin=1,tMax=settings.hoursMax;
    const evaluate=(r,h)=>10*r+40*h+.4*r*h-.1*r*r-4*h*h-settings.fixedCost;
    const x=r=>pad.l+(rMax===rMin?.5:(r-rMin)/(rMax-rMin))*plotW;
    const y=h=>pad.t+(tMax===tMin?.5:1-(h-tMin)/(tMax-tMin))*plotH;
    const minimum=Math.min(evaluate(rMin,tMin),evaluate(rMin,tMax),evaluate(rMax,tMin),evaluate(rMax,tMax));
    const maximum=run.reference.profit;
    const color=value=>{
      const v=maximum===minimum?.5:Math.max(0,Math.min(1,(value-minimum)/(maximum-minimum)));
      const from=[237,243,221],to=[22,76,67];
      return `rgb(${from.map((a,i)=>Math.round(a+(to[i]-a)*v)).join(',')})`;
    };
    let svg=svgStart(width,height,`${t('landscape')}; ${t('referenceValue')}: ${fmt(run.reference.profit)}`);
    const cols=64,rows=36;
    for(let i=0;i<cols;i++) for(let j=0;j<rows;j++){
      const r=rMin+(i+.5)/cols*(rMax-rMin),h=tMin+(j+.5)/rows*(tMax-tMin);
      svg+=`<rect x="${(pad.l+i*plotW/cols).toFixed(2)}" y="${(pad.t+(rows-1-j)*plotH/rows).toFixed(2)}" width="${(plotW/cols+.4).toFixed(2)}" height="${(plotH/rows+.4).toFixed(2)}" fill="${color(evaluate(r,h))}"/>`;
    }
    for(let i=0;i<=4;i++){
      const r=rMin+(rMax-rMin)*i/4,h=tMin+(tMax-tMin)*i/4;
      if(rMax!==rMin||i===2) svg+=text(x(r),height-pad.b+20,fmt(r,1),'text-anchor="middle"');
      if(tMax!==tMin||i===2) svg+=text(pad.l-11,y(h)+4,fmt(h,1),'text-anchor="end"');
    }
    svg+=text(width/2,height-8,t('resourceAxis'),'text-anchor="middle"');
    svg+=`<text class="svg-text" font-size="11" fill="#7c8e7e" transform="translate(16 ${pad.t+plotH/2}) rotate(-90)" text-anchor="middle">${esc(t('hoursAxis'))}</text>`;
    const row=run.history[state.cycle],best={resources:row.bestResources,hours:row.bestHours,profit:row.bestProfit};
    const rx=x(run.reference.resources),ry=y(run.reference.hours),bx=x(best.resources),by=y(best.hours);
    svg+=`<path d="M ${rx-8} ${ry} H ${rx+8} M ${rx} ${ry-8} V ${ry+8}" stroke="white" stroke-width="5"/><path d="M ${rx-8} ${ry} H ${rx+8} M ${rx} ${ry-8} V ${ry+8}" stroke="#142c2b" stroke-width="2"><title>${esc(t('reference'))}: r=${fmt(run.reference.resources)}, t=${fmt(run.reference.hours)}, P=${fmt(run.reference.profit)}</title></path>`;
    svg+=`<circle cx="${bx}" cy="${by}" r="5.5" fill="#142c2b" stroke="#fff" stroke-width="2.5"><title>${esc(t('cycle'))} ${row.cycle}: r=${fmt(best.resources)}, t=${fmt(best.hours)}, P=${fmt(best.profit)}</title></circle>`;
    svg+=`<rect x="${pad.l}" y="${pad.t}" width="${plotW}" height="${plotH}" fill="none" stroke="#a4bda6" stroke-width="1"/></svg>`;
    return svg;
  }
  function renderRun() {
    const run=state.run;
    $('runBadge').textContent=t(run?'complete':'awaitRun'); $('runBadge').classList.toggle('computed',Boolean(run));
    ['exportRunJson','exportRunCsv','historyCycle'].forEach(id=>$(id).disabled=!run);
    if(!run){
      ['metricProfit','metricPosition','metricGap','metricTime','metricEvaluations','metricInitial'].forEach(id=>$(id).textContent='—');
      $('metricRelative').textContent=t('gapNote');$('metricScouts').textContent=t('scoutNote');$('metricImprovement').textContent=t('initialNote');$('runContext').textContent='';
      $('landscapeChart').innerHTML=empty('landscapeEmpty');$('convergenceChart').innerHTML=empty('runEmpty');
      $('historyBody').innerHTML=`<tr><td colspan="7" class="empty-row">${esc(t('runEmpty'))}</td></tr>`;
      $('historyCycle').value='0';$('historyCycle').max='1';$('cycleOutput').textContent='—';$('historyPrev').disabled=true;$('historyNext').disabled=true;return;
    }
    const s=run.settings;
    $('metricProfit').textContent=fmt(run.best.profit,5);
    $('metricPosition').textContent=`${fmt(run.best.resources,3)} / ${fmt(run.best.hours,3)}`;
    $('metricGap').textContent=precise(run.absoluteGap);
    $('metricRelative').textContent=run.relativeGapPct===null?t('noRelative'):`${precise(run.relativeGapPct)}% · ${t('gapNote')}`;
    $('metricTime').textContent=`${precise(run.elapsedMs)} ${t('ms')}`;
    $('metricEvaluations').textContent=fmt(run.evaluations,0);
    $('metricScouts').textContent=t('scoutsCount',{count:fmt(run.scoutVisits,0)});
    $('metricInitial').textContent=fmt(run.initialBest.profit,3);
    $('metricImprovement').textContent=t('lastImprovement',{cycle:fmt(run.lastImprovementCycle,0)});
    $('runContext').textContent=t('runSettings',{n:fmt(s.sources,0),cycles:fmt(s.iterations,0),limit:fmt(s.limit,0),seed:fmt(s.seed,0),r:fmt(s.resourceMax),t:fmt(s.hoursMax),c:fmt(s.fixedCost)})+` · ${t('referenceValue')} = ${fmt(run.reference.profit,5)} · ${run.runtime}`;
    $('historyCycle').max=String(run.history.length-1);$('historyCycle').value=String(state.cycle);
    renderHistory();
  }
  function renderHistory() {
    const run=state.run;if(!run)return;
    const index=Math.max(0,Math.min(run.history.length-1,state.cycle));state.cycle=index;
    $('historyCycle').value=String(index);$('cycleOutput').textContent=`${run.history[index].cycle} / ${run.history.at(-1).cycle}`;
    $('historyPrev').disabled=index===0;$('historyNext').disabled=index===run.history.length-1;
    const start=Math.max(0,Math.min(index-5,run.history.length-11)),end=Math.min(run.history.length,start+11);
    $('historyBody').innerHTML=run.history.slice(start,end).map((row,i)=>`<tr${start+i===index?' class="selected" aria-current="true"':''}><td>${row.cycle}</td><td>${fmt(row.bestProfit,6)}</td><td>${fmt(row.meanProfit,4)}</td><td>${fmt(row.bestResources,5)}</td><td>${fmt(row.bestHours,5)}</td><td>${fmt(row.scoutVisits,0)}</td><td>${fmt(row.evaluations,0)}</td></tr>`).join('');
    $('landscapeChart').innerHTML=landscape(run);
    $('convergenceChart').innerHTML=lineChart([{name:t('bestEver'),color:'#167d68',points:run.history.map(row=>({x:row.cycle,y:row.bestProfit}))},{name:t('populationMean'),color:'#c08a40',points:run.history.map(row=>({x:row.cycle,y:row.meanProfit}))}],{label:t('convergence'),yLabel:t('profit'),selectedX:run.history[index].cycle});
  }
  function renderComparison() {
    const result=state.compare;
    ['exportCompareJson','exportCompareCsv','exportSummaryCsv'].forEach(id=>$(id).disabled=!result);
    $('compareBadge').textContent=result?`${result.runs.length} ${lang==='uk'?'запусків':'runs'}`:t('awaitRun');$('compareBadge').classList.toggle('computed',Boolean(result));
    if(!result){$('comparisonBody').innerHTML=`<tr><td colspan="10" class="empty-row">${esc(t('compareEmpty'))}</td></tr>`;$('comparisonContext').textContent='';$('qualityChart').innerHTML=empty('compareEmpty');$('timeChart').innerHTML=empty('compareEmpty');return;}
    $('comparisonBody').innerHTML=result.summaries.map(s=>`<tr><td>${fmt(s.resourceMax)}</td><td>${fmt(s.iterations,0)}</td><td>${fmt(s.repeats,0)}</td><td>${fmt(s.meanProfit,5)} ± ${precise(s.stdProfit)}</td><td>${fmt(s.bestProfit,4)} / ${fmt(s.worstProfit,4)}</td><td>${precise(s.meanAbsoluteGap)}</td><td>${precise(s.meanRelativeGapPct)}</td><td>${precise(s.meanElapsedMs)}</td><td>${fmt(s.meanEvaluations,1)}</td><td>${fmt(s.meanScoutVisits,1)}</td></tr>`).join('');
    const s=result.baseSettings||result.runs[0].settings;
    const seeds=result.runs.map(r=>r.settings.seed);
    $('comparisonContext').textContent=t('compareSettings',{runs:fmt(result.runs.length,0),groups:fmt(result.summaries.length,0),first:fmt(Math.min(...seeds),0),last:fmt(Math.max(...seeds),0),n:fmt(s.sources,0),t:fmt(s.hoursMax),c:fmt(s.fixedCost),runtime:result.runtime||result.runs[0].runtime});
    const colors=['#167d68','#c08a40','#436a9a','#a3708d','#487e35','#b76240','#527d83','#8f8c37','#6d6ab5','#845d4b'];
    const caps=[...new Set(result.summaries.map(s=>s.resourceMax))].sort((a,b)=>a-b);
    const series=key=>caps.map((cap,i)=>({name:`R = ${fmt(cap)}`,color:colors[i%colors.length],points:result.summaries.filter(s=>s.resourceMax===cap).map(s=>({x:s.iterations,y:s[key]}))}));
    $('qualityChart').innerHTML=lineChart(series('meanAbsoluteGap'),{label:t('qualityChart'),yLabel:t('gap'),zero:true,legend:true});
    $('timeChart').innerHTML=lineChart(series('meanElapsedMs'),{label:t('timeChart'),yLabel:t('ms'),zero:true,legend:true});
  }

  function csv(rows) {
    const keys=Object.keys(rows[0]||{});
    const cell=value=>{const str=value===null||value===undefined?'':String(value);return '"'+str.replaceAll('"','""')+'"';};
    return '\ufeff'+[keys,...rows.map(row=>keys.map(key=>row[key]))].map(row=>row.map(cell).join(',')).join('\r\n');
  }
  function download(name,content,type) {
    const url=URL.createObjectURL(new Blob([content],{type}));
    const anchor=document.createElement('a');anchor.href=url;anchor.download=name;document.body.appendChild(anchor);anchor.click();anchor.remove();setTimeout(()=>URL.revokeObjectURL(url),1000);
  }
  function runRow(run,index) {
    return {run:index+1,...run.settings,bestResources:run.best.resources,bestHours:run.best.hours,bestProfit:run.best.profit,initialResources:run.initialBest.resources,initialHours:run.initialBest.hours,initialProfit:run.initialBest.profit,referenceResources:run.reference.resources,referenceHours:run.reference.hours,referenceProfit:run.reference.profit,absoluteGap:run.absoluteGap,relativeGapPct:run.relativeGapPct,elapsedMs:run.elapsedMs,evaluations:run.evaluations,scoutVisits:run.scoutVisits,lastImprovementCycle:run.lastImprovementCycle,model:run.model,runtime:run.runtime};
  }
  const exportJson=(name,value)=>download(name,JSON.stringify(value,null,2),'application/json;charset=utf-8');
  $('exportRunJson').addEventListener('click',()=>{if(state.run)exportJson('bee-production-run.json',state.run);});
  $('exportRunCsv').addEventListener('click',()=>{if(state.run)download('bee-production-history.csv',csv(state.run.history.map(row=>({...runRow(state.run,0),cycle:row.cycle,cycleBestProfit:row.bestProfit,cycleMeanProfit:row.meanProfit,cycleBestResources:row.bestResources,cycleBestHours:row.bestHours,cycleScoutVisits:row.scoutVisits,cycleEvaluations:row.evaluations}))),'text/csv;charset=utf-8');});
  $('exportCompareJson').addEventListener('click',()=>{if(state.compare)exportJson('bee-production-experiments.json',state.compare);});
  $('exportCompareCsv').addEventListener('click',()=>{if(state.compare)download('bee-production-runs.csv',csv(state.compare.runs.map(runRow)),'text/csv;charset=utf-8');});
  $('exportSummaryCsv').addEventListener('click',()=>{if(state.compare)download('bee-production-summaries.csv',csv(state.compare.summaries),'text/csv;charset=utf-8');});
  $('runForm').addEventListener('submit',runSubmit);$('compareForm').addEventListener('submit',compareSubmit);
  $('runForm').addEventListener('input',()=>{if(state.busy)return;state.run=null;state.cycle=0;state.error=null;state.status='staleRun';renderRun();renderStatus();});
  $('compareForm').addEventListener('input',()=>{if(state.busy)return;state.compare=null;state.error=null;state.status='staleCompare';renderComparison();renderBudget();renderStatus();});
  $('historyCycle').addEventListener('input',()=>{state.cycle=number('historyCycle');renderHistory();});
  $('historyPrev').addEventListener('click',()=>{if(state.run){state.cycle--;renderHistory();}});
  $('historyNext').addEventListener('click',()=>{if(state.run){state.cycle++;renderHistory();}});
  document.querySelectorAll('[data-lang]').forEach(node=>node.addEventListener('click',()=>{
    setLanguage(node.dataset.lang);
    try { const url=new URL(location.href);url.searchParams.set('lang',lang);history.replaceState(null,'',url); } catch { /* Storage still preserves the selection when URL updates are unavailable. */ }
  }));
  document.querySelectorAll('[data-view]').forEach(node=>node.addEventListener('click',()=>showView(node.dataset.view)));
  setLanguage(lang);
})();
