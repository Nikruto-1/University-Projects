# Реалізація та відтворення

## Точна умова

Робота05 вимагає ознайомлення з матеріалами, ML-рекомендаційної системи на основі результатів роботи01 у Jupyter Notebook, графічного вебзастосунку з дослідженням точності, віддаленого розгортання та звіту з5 відповідями. Індивідуальних варіантів немає. Використано погоджений C#-стек: ASP.NET Core є функціональним аналогом Flask/Django/FastAPI; Notebook збережено справжнім .ipynb з C#-ядром. Це продовження початкової теми, а не інший датасет.

## Дані й походження

data/project-data.json серіалізує ResourceCatalog і RoadmapCatalog першої роботи:7 профілів,6 категорій,13 блоків,7×6 інтересів,7×13 оцінок і початкові маршрути.33 оцінки відомі,58 невідомі; NULL не стає0. У data/provenance.json збережено commit і SHA джерел. Це авторський синтетичний приклад, а не поведінка справжніх студентів. Назви блоків ML.NET є темами каталогу; бібліотека ML.NET не використовується рушієм.

CSV: user_id,item_id,rating. Допускаються тільки наявні ID, значення1–5, унікальні пари, щонайменше3 оцінки кожного профілю, до91 пари та20КБ. Числа й canonical SHA зберігають повну round-trip точність. Завантажений CSV не змінює початковий файл і не стає загальним серверним станом.

## Модель

Для користувача й блоку x0=1, xc=((interest_c−1)/4)·weight_c/sum(weight). Початкова content-оцінка роботи01 дорівнює1+4·sum(xc). Ridge навчає7 коефіцієнтів, мінімізуючи mean((y−Xβ)²)+λ·sum(βc²), c1..6. Intercept не штрафується. Нормальні рівняння (XᵀX/n+λD)β=Xᵀy/n розв’язує Cholesky. Це реальне навчання з оцінок, а не вручну задані коефіцієнти. Фіксуються точні normal-equation residual і JSON round trip.

Два базові методи: середня train-оцінка та незмінена content-формула роботи01. Додано validation-змішування ridge й content. Вага α означає частку ridge; вона не є ймовірністю. Прогнози й пояснення мають intercept+6 доданків. Порядок визначає raw score, показана оцінка clipped1..5. Відомі train/validation-блоки вилучаються; test-цілі лишаються кандидатами. Новий профіль з6 інтересами підтримується завдяки контентним ознакам без вигаданих рейтингів. Для відомих блоків без навчальних оцінок теж використовуються ознаки; такі блоки не є новими невідомими ID.

## Протокол точності

Для кожного профілю пари сортуються за SHA256(seed|user|item): перша test, друга validation, решта train. Початковий seed9 — параметр відтворення, а не номер варіанта. Поділ19/7/7 не часовий: timestamp у даних немає. Інтереси й описи є заданими ознаками першої роботи. λ[0.001,0.01,0.1,1] обирається за raw validation-MSE, tie меншеλ. Далі α[0,.25,.5,.75,1] обирається на тій самій validation, tie меншеα. Після добору — нове навчання на26 train+validation оцінках. Test7 не добирає параметри. Кожен метод оцінено на тих самих7 мітках.

Основні MSE,RMSE,MAE використовують сирі прогнози. Помилки після обмеження1..5 наведені окремо. Невідомі рейтинги не є негативами, тому precision/recall на всіх неоцінених блоках не вигадуються. Малий test і послідовний добірλ/α можуть бути нестабільними. Не обираємо seed за test.

Початковий результат:λ0.01,α0.5. Raw test-RMSE: середнє0.742246; content1.190238; ridge0.780758; blend0.938797. Навчена модель краща за початкове content-ранжування, але середнє трохи точніше. Це чесний результат навчального набору, не доказ реальної користі чи ймовірності завершення курсу.

## Архітектура та розгортання

src/Pathway.Core містить дані, ознаки, Cholesky/ridge, оцінювання й перевірки. src/Pathway.Web надає API та EN/UK інтерфейс. Notebook збирає та підключає той самий Core.dll. POST api/train отримує CSV/seed; POST api/recommend — той самий CSV/options і профіль, інтереси, метод,TopK. Кеш на екземпляр обмежений4 моделями й має ключ SHA даних+seed. Після втрати кешу та сама конфігурація відтворюється. Пізня браузерна відповідь не підміняє новішу рекомендацію.

Dockerfile збирає справжній ASP.NET Core образ і виконує37 перевірок. На Master’s Hub модуль приєднується до наявного спільного .NET-контейнера, без нового сервісу. Kestrel є production-входом; TLS і маршрутизацію забезпечує платформа. Звіти, локальне Jupyter-оточення, bin/obj та повний SDK не додаються до runtime-образу. У коді немає секретних параметрів. Локальний Docker-рушій на машині не встановлено; Linux-контейнер перевіряється фактичним Vercel build і публічними HTTP/браузерними сценаріями.

У матеріалах є технічні помилки: coast/Coast неузгоджені; index≠ID після видалення; PATCH за truthiness пропускає0/false й змінює тільки перше поле; опис400 не відповідає404 у коді; docker build потребує пробілу перед контекстом; Django runserver не є production-сервером. Це розглянуто при читанні, а незавершений CRUD-приклад не видається за виконану ML-систему. Завдання05 не вимагає повторного запуску всіх прикладів, як завдання04.

## Локальний запуск

Потрібен .NET SDK10. Із папки проєкту:
~~~sh
dotnet run --project src/Pathway.Web -c Release -- verify --output evidence/verification.json
dotnet run --project src/Pathway.Web -c Release -- train --output results/training.json
dotnet run --project src/Pathway.Web -c Release -- serve
~~~
Адреса http://127.0.0.1:5099/apps/learning-paths/ .

Для контейнера:
~~~sh
docker build -t pathway-studio .
docker run --rm -p 5099:8080 pathway-studio
~~~

## C# Jupyter Notebook

notebooks/learning-paths.ipynb містить9 фактично виконаних C#-комірок, текстові результати та SVG RMSE. Ядро .NET Interactive1.0.707101 зафіксовано у .config/dotnet-tools.json. Середовище виконання містить nbclient0.11.0,nbformat5.11.1,jupyter-client8.10.0,ipykernel7.4.0; Python тут керує протоколом Jupyter, а не виконує машинне навчання.

~~~sh
dotnet tool restore
dotnet tool run dotnet-interactive -- jupyter install
python -m venv .venv
# Activate .venv for your shell
python -m pip install -r notebooks/requirements.txt
python tools/execute_notebook.py
~~~

Запускайте python з активованого .venv. Виконаний файл створюється в results/executed-learning-paths.ipynb. Для графічного відкриття можна використати JupyterLab після окремого встановлення jupyterlab або розширення Polyglot Notebooks у VS Code; ядро .NET(C#), робоча папка notebooks. Стан виконання й SHA — evidence/notebook-verification.json. Результат Notebook точно збігається з CLI; ядро не входить до вебобразу.

## Первинні джерела

- [Концепція роботи01](../01-programming-recommendations/)
- [Ridge regression](https://scikit-learn.org/stable/modules/linear_model.html#ridge-regression-and-classification)
- [.NET Interactive Jupyter](https://github.com/dotnet/interactive/blob/main/docs/NotebookswithJupyter.md)
- [ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/overview)
- [Azure App Service Python](https://learn.microsoft.com/en-us/azure/app-service/quickstart-python)
- [Render Flask](https://render.com/docs/deploy-flask)
- [Vercel Services](https://vercel.com/docs/services)
