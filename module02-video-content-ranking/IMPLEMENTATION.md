# Реалізація ранжування відео

## Умова та обсяг

Варіант 9: консольна програма ранжує п’ять описів відео за запитом «пояснення основ роботи нейронних мереж простими словами». Реалізовані BM25, усереднення FastText-векторів і ColBERT з локальними ембеддингами; оцінюються MAP@10, nDCG@10 та час на запит. Тексти без змін містяться в data/corpus.json. Питання 9, 19, 29, 39 розподілено з кроком 10 за схемою попереднього модуля; сам документ не задає цієї відповідності.

## Стек і структура

C# / .NET 10 реалізує розрахунки, консоль, ASP.NET Core API та локальне ONNX-кодування. HTML/CSS/JavaScript відображає фактичні відповіді сервера, EN основна, UK додаткова. Python tokenizers 0.22.2 лише перетворює текст на token IDs офіційним tokenizer.json; нейронний inference виконує Microsoft.ML.OnnxRuntime 1.32.0 на C#. ML.NET тут не використовується: потрібні готові FastText та ColBERT, а не інша модель зі схожою назвою.

~~~text
src/VideoRanking.Core/       алгоритми, метрики, валідація та перевірки
src/VideoRanking.Console/    необхідний консольний застосунок
src/VideoRanking.Web/        API й повний вебінтерфейс
data/                       початкові тексти, справжні компактні вектори, provenance
tools/ColbertEncoder/        локальний C# ONNX encoder
tools/prepare_query.py       підготовка файла власного запиту
examples/custom-query.json  справжній файл нового запиту для завантаження
evidence/                   фактичні протоколи перевірок
~~~

## Запуск

Потрібний .NET SDK 10. Усі дані стандартної задачі включені; Python, ONNX та завантаження моделей для цього не потрібні.

~~~sh
dotnet run --project src/VideoRanking.Console -c Release -- compare
dotnet run --project src/VideoRanking.Console -c Release -- compare --query-id Q4 --iterations 200 --output results/q4.json
dotnet run --project src/VideoRanking.Console -c Release -- verify
dotnet run --project src/VideoRanking.Console -c Release -- compare --embedding examples/custom-query.json
dotnet run --project src/VideoRanking.Web -c Release
~~~

Вебадреса http://127.0.0.1:5100/apps/video-content-ranking/ . ASPNETCORE_URLS змінює порт. POST api/compare приймає queryId або queryText, k1 (0.1–3), b (0–1), iterations (20–1000), необов’язкові grades (п’ять цілих 0–3) та embedding. GET api/query-embedding/Q1 повертає компактний сумісний файл готового запиту. GET api/config і api/verification показують походження моделей та чисельні перевірки.

## Власний текстовий запит

Будь-який новий запит потребує справжнього контекстного кодування ColBERT тією самою моделлю, що й п’ять документів. Для збереження компактного Vercel runtime це робиться локально. Файл завантажується в інтерфейсі, після чого всі три методи обчислюються на сервері. Передбачено перевірку тексту, ревізії, tokenizer SHA, форми та норм векторів і покриття нових слів. Вектори користувача не мають криптографічного підтвердження походження. Завантажені дані не зберігаються на сервері й не змінюють спільний корпус. У браузері ліміт файла 1 МБ; сервер також обмежує токени128 та нові слова500.

~~~sh
python -m venv .venv
# активуйте .venv засобами своєї ОС
python -m pip install -r tools/requirements.txt
python tools/download_model.py --output models/jina-colbert-v2
python tools/prepare_query.py --model-dir models/jina-colbert-v2 --query "просте пояснення нейронних мереж" --output results/query.json
dotnet run --project src/VideoRanking.Console -c Release -- compare --embedding results/query.json
~~~

У вебінтерфейсі оберіть «Власний текст і файл ембеддингів» та завантажте results/query.json. Можна відразу перевірити examples/custom-query.json. При новій лексиці інструмент потоково знаходить потрібні слова у справжньому українському FastText .vec.gz. Якщо слова немає у текстовому словнику, він завершується з поясненням; цей зріз не генерує OOV-вектори. Для таких слів потрібні справжні subword-вектори офіційного binary FastText або інше формулювання. Непідготовлений запит не видається за повноцінний ColBERT: API повертає unavailable, а інтерфейс вимагає файл.

Повний локальний ONNX model.onnx_data має 2 233 790 464 байти плюс граф і tokenizer. Не завантажуйте ці файли на Vercel або в Git. Завантажувач фіксує revision та перевіряє SHA256; джерела наведені в data/provenance.json. Для нових запитів потрібен достатній обсяг RAM для ONNX-моделі.

## Алгоритми

BM25: Unicode NFKC, нижній регістр, слова з Unicode-літер, явні стоп-слова «в, з, і, й, та, як, того, для», без stemming. Унікальні терми запиту; IDF=ln(1+(N−df+0.5)/(df+0.5)); внесок IDF·tf·(k1+1)/(tf+k1·(1−b+b·dl/avgdl)). Нічиї розв’язуються за ID V1–V5.

FastText: справжні українські300D вектори cc.uk.300.vec, Common Crawl + Wikipedia. Середні обчислюються за всіма відомими словами з урахуванням повторень, після тієї самої лексичної обробки. Оцінка — cosine середніх. Нульовий вектор дає0 із явним показом покриття. Текстовий зріз не виконує власного subword inference. У початкових п’яти описах та п’яти запитах покриття100%.

ColBERT: jinaai/jina-colbert-v2, точна ревізія a9dc5cd7293d4c71dbbba04829923ba4d0e4f6ea. Фактичний ONNX output text_embeds має форму [1,tokens,128]. Role markers [QueryMarker]/[DocumentMarker] включені у вхід. Спеціальні та суто пунктуаційні токени не беруть участі у score; кожний збережений токен L2-нормалізовано. Score=sum_i max_j dot(q_i,d_j). Це спрощений локальний ColBERT без query-mask expansion та без перенавчання; не sentence cosine під назвою ColBERT. Видимі найкращі токенні збіги в сумі точно дають score.

## Оцінювання й межі

Умова не задає qrels. Авторські оцінки0–3 зафіксовано до отримання векторів, моделі на них не навчаються. Binary relevance≥2; AP@10 — сума precision на релевантних позиціях, поділена на min(R,10); MAP — середнє AP за запитами. nDCG використовує gain2^grade−1 і discount log2(rank+1). Немає позитивних міток — метрика null. Для одного початкового Q1 MAP дорівнює AP. Q2–Q5 — чітко позначені додаткові авторські запити, не нові відео й не репрезентативний датасет. За cutoff10 повертається лише5 наявних описів. Власні мітки змінюють метрики обраного запиту, але не замінюють frozen macro-протокол.

Час:20 прогрівальних запусків і20–1000 повторів Stopwatch, медіана, P95 та середнє в мікросекундах. Вимірюються оцінки та сортування, лексична токенізація BM25/FastText, середній FastText-вектор запиту або MaxSim із готовим нейронним запитом. Документні вектори готові. Виключені нейронне кодування, читання файлів, завантаження, мережа, JSON і пояснення. Окремий час офлайн-кодування міститься в colbert.json. Це не end-to-end порівняння повної затримки, а дозволений умовою сценарій локальних ембеддингів на дуже малому корпусі. Різні raw scores між методами не порівнюються без нормалізації.

## Походження та ліцензії

[FastText](https://fasttext.cc/docs/en/crawl-vectors.html): Grave et al.,2018; pretrained Ukrainian300D, CC BY-SA3.0. Поширюваний зріз векторів зберігає цю ліцензію та атрибуцію. [Jina ColBERT v2](https://huggingface.co/jinaai/jina-colbert-v2): Jina AI, CC BY-NC4.0, лише некомерційне використання. Код, вектори й навчальна мета не скасовують обмежень джерел. ONNX graph SHA03216ed7aff7612b820f2efca4572882b35271da5b59c6f0ab68970add3f5d45; external data SHA5aa00885d07692eeaab3866ef28e3358cd47cd8f72590aef4966c66f18bf272a. Підготовка векторів не використовувала qrels. У runtime немає зовнішніх inference API, паролів, токенів або багатогігабайтних ваг.
