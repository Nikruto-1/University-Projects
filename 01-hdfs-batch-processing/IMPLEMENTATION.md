# Реалізація та запуск: Лабораторна робота № 1 — варіант 9, C#

Застосунок реалізує пакетну обробку текстових файлів у справжній HDFS із використанням MapReduce: завантаження → підрахунок рядків → запис результату → перегляд каталогу. За дозволом викладача прикладну частину виконано мовою **C# / ASP.NET Core 8**. Стандартні Java-процеси Apache Hadoop виконують лише функції фреймворку: NameNode, DataNode та Hadoop Streaming / LocalJobRunner. Власних Java-класів у проєкті немає. `pom.xml` лише завантажує незмінені залежності Hadoop 3.3.6.

Один екземпляр створює окрему HDFS із **1 NameNode, 1 DataNode, replication=1**, блоком 1 MiB та випадковими локальними портами. Дані ізольовані за унікальним каталогом екземпляра, не підключаються повторно після перезапуску й призначені для навчальної демонстрації. При завершенні застосунку дочірні процеси зупиняються. Каталоги з логами й даними залишаються у `runtime/instance-*` для перевірки; наступний запуск використовує новий каталог. Існуючі каталоги HDFS ніколи не форматуються. Робота MapReduce реальна, але виконується локальним **LocalJobRunner без YARN**, а не багатовузловим кластером. Параметр replication=1 не забезпечує резервної копії блока.

## Запуск Docker

Потрібен Docker із Linux-контейнерами. Багатоетапне збирання завантажує vendor jars через Maven 3.9.9 / Java 11, компілює C# SDK .NET 8 і створює образ ASP.NET Core 8 з JRE 11.

```sh
docker build -t hdfs-batch-csharp .
docker run --rm -p 5063:80 hdfs-batch-csharp
```

Відкрити `http://localhost:5063/apps/hdfs-batch-processing/`. Перший запуск очікує готовності NameNode й одного живого DataNode перед відкриттям HTTP-сервера. Назовні контейнера опубліковано лише вебпорт; порти HDFS залишаються на loopback усередині контейнера. Робочі каталоги та логи контейнера створюються в доступному для запису `/tmp/hdfs-runtime/instance-*`.

Перевірка всього конвеєра в контейнері:

```sh
docker run --rm hdfs-batch-csharp --verify
docker run --rm hdfs-batch-csharp embedded-demo
```

## Локальний запуск у Linux

Потрібні .NET 8 SDK, Java 11 JRE/JDK і Maven. Для відтворюваності використовуйте Maven 3.9.9. Нативний запуск Hadoop у Windows потребує додаткових нативних компонентів; рекомендований шлях у Windows — Docker / Linux.

```sh
mvn -B org.apache.maven.plugins:maven-dependency-plugin:3.6.1:copy-dependencies -DincludeScope=runtime -DoutputDirectory=vendor
dotnet publish HdfsBatch.csproj -c Release -o publish
export HADOOP_VENDOR_DIR="$PWD/vendor"
export HDFS_WORKSPACE="$PWD/runtime"
dotnet publish/HdfsBatch.dll --verify --unit-only
dotnet publish/HdfsBatch.dll --verify
dotnet publish/HdfsBatch.dll embedded-demo --output result.json
dotnet publish/HdfsBatch.dll serve
```

`--verify --unit-only` виконує лише чисті C# перевірки й не потребує Hadoop. `--verify` додатково запускає справжню HDFS, перевіряє базовий цикл «завантажити → прочитати → порахувати рядки в C# → записати результат → переглянути каталог» та три задачі Hadoop Streaming: стандартний набір, порожній файл і CRLF / Unicode / відсутність кінцевого переносу. Результати фактично виконаних перевірок зберігаються у `test-results.json`. Результат стандартного набору записується у `result.json`. Додаткова перевірка запускає ASP.NET Core як окремий процес, перевіряє JSON API за префіксом адреси застосунку, обробляє пакет через POST і завантажує HTML-сторінку. Повний набір містить 13 перевірок.

## Компоненти

| Файл | Призначення |
|---|---|
| `Program.cs` | Команди `serve`, `embedded-demo`, `mapper`, `reducer`, `--verify`; HTTP API |
| `HadoopRuntime.cs` | Унікальна конфігурація HDFS, форматування лише нового сховища, запуск стандартних процесів Hadoop і Streaming |
| `HdfsClient.cs` | Справжній WebHDFS: MKDIRS, двоетапний CREATE, OPEN, GETFILESTATUS, LISTSTATUS |
| `Streaming.cs` | C# mapper і reducer; stdin/stdout — протокол Hadoop Streaming |
| `BatchService.cs` | Валідація, пакетне завантаження, запуск MapReduce, читання виходу, підсумковий TSV і список каталогу |
| `Verification.cs` | Чисті C# перевірки й фактичні інтеграційні перевірки HDFS / MapReduce |
| `wwwroot/` | Інтерфейс українською / англійською; статичні файли ASP.NET Core |
| `pom.xml` | Лише резолвер незмінених Apache Hadoop 3.3.6 залежностей; без Java-застосунку й тестових minicluster залежностей |

## Алгоритм

1. Сервер приймає 1–12 файлів. Кожне ім’я відповідає `[A-Za-z0-9_-]{1,64}.txt`, вміст — не більш як 65536 UTF-8 байтів; дублікати, `null` і некоректні UTF-16 сурогати відхиляються.
2. Через WebHDFS створюється `/runs/<runId>/input`, потім файли завантажуються двоетапним CREATE. NameNode повертає JSON `Location`; перенаправлення перевіряється на дозволені loopback-порти приватного кластера.
3. Стандартний Hadoop Streaming читає **HDFS input** і запускає `dotnet /absolute/path/HdfsBatch.dll mapper`. Для кожного рядка C# mapper виводить `<відносний шлях>\t1`, використовуючи `mapreduce_map_input_file` / `map_input_file`. Порожні рядки враховуються. Відносний шлях не змішує однакові базові імена в різних вкладених каталогах.
4. Hadoop виконує shuffle та сортування. Команда `dotnet /absolute/path/HdfsBatch.dll reducer` сумує значення для кожного ключа типом `long` із перевіркою переповнення; вихід пишеться Hadoop у **HDFS output**.
5. Застосунок читає `part-*` із HDFS. Порожній вхідний файл не створює mapper-записів: його нульове значення додається лише після перевірки фактичної HDFS-метаінформації `length=0`. Зведений `result.tsv` з усіма файлами також записується в HDFS, включно з порожніми файлами.
6. Сервер також читає завантажені файли назад із HDFS, перевіряє збіг байтів та обчислює SHA-256 прочитаних даних. Він читає вихідні файли та рекурсивно виконує LISTSTATUS для каталогу запуску. Статистика задачі береться з реального журналу Hadoop; якщо лічильник не опублікований, JSON містить `null`. ID задачі — фактичний `job_local...` із журналу.

Hadoop TextInputFormat визначає межі рядків; символи LF / CRLF і останній рядок без кінцевого переносу підтримуються. Порожній файл має 0 рядків, файл із одним LF — 1 порожній рядок. Стандартний набір: `alpha.txt=3`, `beta.txt=4`, `unicode.txt=2`, `empty.txt=0`, разом **9**. Ці значення підтверджено під час повної перевірки Linux-образу та повторним запуском опублікованого HTTP API.

## HTTP API

Усі URL відносні до `/apps/hdfs-batch-processing/` (префікс змінюється через `HDFS_PATH_BASE`).

- `GET api/config`: `ready`, `mode`, `hadoopVersion`, `maxFiles`, `maxFileBytes`, `samples`.
- `GET api/health`: готовність екземпляра.
- `GET api/verification`: фактичні результати перевірок під час збирання образу.
- `GET api/examples`: записаний результат контрольного запуску під час збирання, окремий від нових запусків API.
- `GET api/runtime`: фактичні версії .NET та Java образу.
- `POST api/run`: `{"files":[{"name":"alpha.txt","content":"one\ntwo\n"}]}`.

Результат `api/run`: `runId`, `mode`, `hdfsUri`, `namenode`, `dataNodeCount`, `replication`, `inputPath`, `outputPath`, `files` (байти, SHA-256, рядки), `totalLines`, `job` (ID, стан і фактичні nullable-лічильники), `outputFiles`, `directory`, `durationMs`. Підтримується лише приватна HDFS цього екземпляра та LocalJobRunner; підключення до зовнішньої HDFS і YARN не реалізовано. Довільні HDFS URI, шляхи й команди через вебінтерфейс не приймаються. Один семафор допускає лише одну задачу одночасно; паралельний запит відхиляється негайно з HTTP 429 без черги очікування. Ліміт HTTP-тіла — 1 MiB.

Пам’ять Java обмежена: NameNode 256 MiB heap, DataNode 128 MiB heap, Streaming 256 MiB heap; одночасно виконується один map і один reduce task. Stdout/stderr процесів асинхронно виводяться в окремі файли без блокування каналів. Mapper/reducer не пишуть службових логів у stdout.

## Офіційні джерела

- [HDFS Architecture](https://hadoop.apache.org/docs/r3.3.6/hadoop-project-dist/hadoop-hdfs/HdfsDesign.html)
- [WebHDFS REST API](https://hadoop.apache.org/docs/r3.3.6/hadoop-project-dist/hadoop-hdfs/WebHDFS.html)
- [Hadoop Streaming](https://hadoop.apache.org/docs/r3.3.6/hadoop-streaming/HadoopStreaming.html)
- [MapReduce Tutorial](https://hadoop.apache.org/docs/r3.3.6/hadoop-mapreduce-client/hadoop-mapreduce-client-core/MapReduceTutorial.html)

Повні відповіді на всі десять контрольних питань наведено в окремому звіті до лабораторної роботи.

## Перевірений результат і скріншоти

[Відкрити на Master’s Hub](https://masters-hub-nikruto.vercel.app/#/apps/01-hdfs-batch-processing). Усі 13 перевірок пройшли. Опублікований API повторно обробив стандартні 4 файли — 9 рядків, а окремий пакет CRLF / Unicode / порожній файл — 4 рядки. Три некоректні пакети відхилено з HTTP 400.

![Вхідні файли](assets/workspace.jpg)

![Результати MapReduce](assets/results.jpg)

![Вихід і каталог HDFS](assets/output.jpg)

![Архітектура та питання](assets/concepts.jpg)
