# Методи та інформаційні технології обробки великих даних

Навчальні проєкти з пакетної обробки, MapReduce, ETL, аналітичного SQL, координації обчислень, візуалізації та OLAP-аналізу рейтингів.

Гілка містить самостійні проєкти цієї дисципліни з вихідним кодом та описом реалізації.

| № | Тема | Технології | Проєкт |
| --- | --- | --- | --- |
| 01 | Пакетна обробка текстових файлів у HDFS | C#, .NET 8, ASP.NET Core, Apache Hadoop 3.3.6, WebHDFS, Hadoop Streaming, Docker | [01-hdfs-batch-processing](01-hdfs-batch-processing/) |
| 02 | Спільні інтереси користувачів MovieLens | C#, .NET 10, ASP.NET Core, локальний MapReduce, PLINQ, HTML, CSS, JavaScript | [02-movie-interest-neighbors](02-movie-interest-neighbors/) |
| 03 | ETL аналіз споживчих кредитів | C#, .NET 10, ASP.NET Core, DuckDB SQL, System.Text.Json, Parquet/ZSTD, HTML, CSS, JavaScript | [03-loan-portfolio-etl](03-loan-portfolio-etl/) |
| 04 | Агрегація продажів за категоріями — варіант 9 | C#, .NET 10, DuckDB SQL, Parquet/ZSTD | [04-retail-category-analytics](04-retail-category-analytics/) |
| 05 | Координація кластера через ZooKeeper — варіант 9 | C#, .NET 10, Apache ZooKeeper 3.9.7, ZooKeeperNetEx | [05-cluster-coordination](05-cluster-coordination/) |
| 06 | Візуальний аналіз міжнародної торгівлі — варіант 9 | C#, .NET 10, ASP.NET Core, D3.js, World Bank WDI/WITS | [06-trade-visual-analytics](06-trade-visual-analytics/) |
| М01 | Аналіз вимірювань IoT-сенсорів | C#, .NET 10, ASP.NET Core, DuckDB SQL, Parquet/ZSTD, Parallel.For, HTML, CSS, JavaScript, SVG | [module-01-iot-sensor-analytics](module-01-iot-sensor-analytics/) |
| М02 | MapReduce та OLAP рейтингів магазинів — варіант 9 | C#, .NET 10, ASP.NET Core, DuckDB SQL, Parallel.For | [module-02-store-rating-analytics](module-02-store-rating-analytics/) |
| КР | Аналіз і прогнозування динаміки фондового ринку — Market Lens | Python, FastAPI, DuckDB, Parquet/ZSTD, scikit-learn, Finnhub REST/WebSocket | [coursework-market-lens](coursework-market-lens/) |

[Предмет на платформі](https://masters-hub-nikruto.vercel.app/#/courses/big-data-processing) · [University Projects](https://github.com/Nikruto-1/University-Projects/tree/main)

Виконав **Микола Космачевський**.


Роботи 01–06 і модулі 01–02 мають активні вебреалізації на платформі. Повний код і [готові звіти](reports/) зберігаються в цій гілці.

Курсова Market Lens: [Word](coursework-market-lens/deliverables/Kursova_Market_Lens_Kosmachevskyi_Formatted_Corrected.docx), [PDF](coursework-market-lens/deliverables/Kursova_Market_Lens_Kosmachevskyi_Formatted_Corrected.pdf), [документи з RTF](coursework-market-lens/deliverables/Market_Lens_Documents.zip), [інструкція для захисту](coursework-market-lens/DEFENSE.md). Застосунок запускається локально; командами відновлюється зафіксований набір Kaggle v246. Ключ Finnhub зберігається окремо й у Git не входить.
