# Реалізація Cluster Pulse

Програма виконує сценарій варіанта 9 зі справжнім Apache ZooKeeper 3.9.7 та п’ятьма окремими C#-процесами, а не логічними вузлами в одному масиві. Кожен має окремі PID, TCP-сесію, ephemeral-реєстрацію та ephemeral sequential-кандидата у виборах. Обчислювальне навантаження — квадрат числа `9 + task_id` та контрольована затримка, як у демонстраційному прикладі методички.

## Відповідність технологій

| У методичці | У виконаній роботі | Чому |
| --- | --- | --- |
| Python 3, venv, pip | C#, .NET SDK 10, csproj, NuGet | Дозволений викладачем власний стек; залежності задає файл проєкту |
| Kazoo | ZooKeeperNetEx 3.4.12.4 | Асинхронний .NET-клієнт протоколу ZooKeeper |
| Apache ZooKeeper | Apache ZooKeeper 3.9.7 | Справжній сервер; семантика znode та сесій не імітується |
| Java 8 або вище | Java 21 | Середовище виконання серверної частини ZooKeeper |
| Окремі worker-скрипти | Окремі процеси `dotnet ... worker` | Кожен клієнт реально завершується й отримує новий PID після перезапуску |
| Вебсторінка стану | ASP.NET Core та потоковий NDJSON | Показники, watcher-події, черга, дерево, результати й експорт у двох мовах |

ZooKeeperNetEx — сторонній .NET-клієнт із Apache-2.0 ліцензією, а не офіційний .NET SDK Apache. Потрібні операції перевірено з сервером 3.9.7. Сучасні persistent recursive watch API тут не використовуються; одноразові watches встановлюються повторно.

## Структура та алгоритми

Кожен запуск має окремий namespace `/university-runs/<run-id>`. Усередині: `/services/workers`, `/election`, `/tasks/queue`, `/tasks/claims`, `/tasks/results`, `/control`, тимчасовий `/claim-lock`.

Продюсер створює persistent sequential-вузли `task-0000000000` тощо. Короткий ephemeral lock впорядковує вибір найранішої вільної задачі. Multi-транзакція перевіряє версію задачі, створює ephemeral claim і збільшує версію даних із власником та номером спроби. Результат фіксується іншою multi-транзакцією: перевірка версії, створення persistent-результату, видалення задачі та claim. Застаріла спроба не може підтвердити результат після нового захоплення з вищою версією.

Після аварійного завершення процесу його сесія певний час ще існує. Коли ZooKeeper її завершує, claims і реєстрація прибираються, а persistent-задача залишається. Інший worker бере її повторно. Спроби є at-least-once; один збережений результат детермінованої задачі не є загальною гарантією exactly-once зовнішніх дій. Паралельне завершення не зобов’язане бути FIFO.

У виборах перемагає найменший sequential-номер. Учасники стежать за безпосереднім попередником, а не всі за лідером. У сценарії worker-1 та worker-2 зупиняються під час утримання перших задач, worker-3 стає лідером; повернення одного зупиненого worker додає нового кандидата наприкінці.

## Локальний запуск

Потрібні .NET SDK 10, Java 21 та розпакований **бінарний** дистрибутив Apache ZooKeeper 3.9.7 із каталогу [Apache](https://zookeeper.apache.org/releases/). Код і конфігурація входять у цей проєкт; Java та сторонні JAR не комітяться. Середовище Python не потрібне.

У PowerShell задайте фактичні шляхи до своїх інструментів:

```powershell
$env:ZOOKEEPER_HOME='D:\Tools\apache-zookeeper-3.9.7-bin'
$env:JAVA_HOME='D:\Tools\jdk-21'
dotnet restore
dotnet run -c Release -- verify --output evidence/verification.json
dotnet run -c Release -- serve
```

Адреса: `http://127.0.0.1:5070/apps/cluster-coordination/`. Змінні середовища містять шляхи до локальних програм, а не секрети. Замість JAVA_HOME можна задати повний шлях JAVA_EXECUTABLE. У Linux/macOS аналогічні змінні задаються через `export`.

Консольне виконання того самого сценарію:

```text
dotnet run -c Release -- run --tasks 20 --duration 700 --restart 1 --output results/run.json
dotnet run -c Release -- run --tasks 10 --duration 200 --restart 2 --output results/minimum.json
```

Для окремого вже налаштованого локального ZooKeeper можна запускати worker вручну: `dotnet ClusterCoordination.dll worker --connect 127.0.0.1:2181 --root /prepared-namespace --name worker-1 --generation 1`. Namespace і persistent-шляхи мають бути створені контролером; повне відтворення з продюсером виконує команда `run`. Автоматичний сценарій сам створює `zoo.cfg`, сервер і п’ять процесів, потім прибирає лише власні ресурси.

Docker-варіант не потребує локальної Java:

```text
docker build -t cluster-coordination .
docker run --rm -p 5070:80 cluster-coordination
```

## Межі вебверсії

10–40 задач, 200–1500 мс базової затримки, перші дві задачі — щонайменше 1500 мс для повторюваного збою. П’ять worker і один перезапуск, один активний сценарій на екземпляр сервісу, таймаут 85 секунд. JVM має heap до 128 МБ; C#-worker — GC heap до 64 МБ. Це межі купи, а не повного споживання пам’яті процесом.

ZooKeeper доступний лише на loopback. Namespace та тимчасові серверні дані ізольовані; після запуску чи скасування дочірні процеси зупиняються. Вебпанель після завершення показує збережений знімок. Дані persistent-вузлів переживають відмову worker у межах запуску, але не розгортання Vercel. Це не промислова черга, не багатовузловий ансамбль і не тест відмов самого сервера ZooKeeper. Live-показники читаються кількома операціями, тому можуть короткочасно відображати перехідний стан.

Публічний сервер не приймає довільні адреси ZooKeeper, імена процесів чи програмний код. Після завершення можна скачати ZIP із `run.json`, `results.csv`, `membership.csv`, зразком `zoo.cfg` та описом семантики. Word-звіт зберігається окремо в приватній гілці GitHub і не входить у розгортання.

## Джерела

- [Apache ZooKeeper Programmer’s Guide](https://zookeeper.apache.org/doc/r3.9.7/zookeeperProgrammers.html)
- [Apache ZooKeeper Recipes](https://zookeeper.apache.org/doc/r3.9.7/recipes.html)
- [Apache ZooKeeper Administrator’s Guide](https://zookeeper.apache.org/doc/r3.9.7/zookeeperAdmin.html)
- [Вихідний код .NET-клієнта](https://github.com/shayhatsor/zookeeper)
- [ZooKeeperNetEx у NuGet](https://www.nuget.org/packages/ZooKeeperNetEx/3.4.12.4)
