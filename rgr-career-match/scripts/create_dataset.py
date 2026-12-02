"""Author-defined synthetic scenarios; no scraped jobs or real personal data.
Qrels are scenario judgments, not independent human annotations or hiring outcomes.
They use manually specified role/seniority judgments, not ranker scores.
"""
import json, pathlib, hashlib
ROOT=pathlib.Path(__file__).resolve().parents[1]
(ROOT/'data').mkdir(exist_ok=True)
specs=[
('Junior .NET Backend','backend',0,['csharp','dotnet','sql','git'],['aspnet','testing'],'Створення HTTP API для каталогу товарів. Робота з базою даних і виправлення помилок під наглядом наставника.'),
('ASP.NET API Developer','backend',2,['csharp','aspnet','sql','efcore','git'],['docker','testing'],'Розробка REST API для вебсервісів, валідація запитів та збереження даних через ORM.'),
('Senior Backend Engineer','backend',5,['csharp','aspnet','sql','docker','testing'],['redis','kubernetes'],'Проєктування серверної архітектури, аналіз продуктивності та наставництво інженерів.'),
('Microservices Developer','microservices',3,['csharp','aspnet','docker','rabbitmq','testing'],['redis','kubernetes'],'Розподілені сервіси, асинхронний обмін повідомленнями, повторна обробка подій та стійкість до збоїв.'),
('Cloud .NET Engineer','cloud',3,['csharp','dotnet','azure','docker','cicd'],['kubernetes','sql'],'Розгортання хмарних застосунків, автоматизація доставки та спостережуваність у Microsoft Azure.'),
('React .NET Full Stack','fullstack',2,['csharp','aspnet','react','typescript','sql'],['docker','testing'],'Інтерфейси вебзастосунків та серверна логіка. Компоненти React, керування станом і REST API.'),
('Angular .NET Full Stack','fullstack',3,['csharp','aspnet','angular','typescript','sql'],['testing','cicd'],'Корпоративний вебкабінет з Angular та інтеграцією серверних кінцевих точок.'),
('Blazor Application Developer','blazor',1,['csharp','blazor','aspnet','sql'],['efcore','testing'],'Інтерактивні вебформи, компоненти Blazor, серверна валідація та доступ до даних.'),
('WPF Desktop Developer','desktop',2,['csharp','wpf','dotnet','sql'],['testing','git'],'Настільна програма для Windows, прив’язування даних, MVVM та офлайн-режим.'),
('Unity C# Developer','gamedev',1,['csharp','unity','git'],['testing'],'Ігрова логіка, фізика, анімації та профілювання мобільної гри в Unity.'),
('QA Automation .NET','qa',2,['csharp','testing','selenium','git'],['sql','cicd'],'Автоматизація перевірок вебінтерфейсу, регресійні сценарії та звіти про дефекти.'),
('SDET API Testing','qa',3,['csharp','testing','aspnet','cicd'],['docker','sql'],'Інтеграційні тести HTTP API, тестові контейнери та підтримка конвеєра якості.'),
('Data Engineer .NET','data',3,['csharp','sql','etl','python'],['azure','docker'],'Пакетні ETL-процеси, контроль якості даних, завантаження таблиць і розклад обробки.'),
('SQL Reporting Developer','data',1,['sql','etl','git'],['csharp','python'],'Аналітичні SQL-запити, звітні таблиці, перевірка агрегацій і підготовка даних.'),
('DevOps Azure Engineer','devops',3,['azure','docker','kubernetes','cicd'],['csharp','git'],'Інфраструктура контейнерів, автоматизація випусків, моніторинг і відновлення сервісів.'),
('Junior React Developer','frontend',0,['react','typescript','git'],['testing'],'Клієнтський інтерфейс, адаптивна верстка та компоненти. Серверна розробка не є основним обов’язком.'),
('Python Backend Developer','python',2,['python','sql','docker','git'],['testing'],'Серверні застосунки на Python, HTTP API і фонова обробка даних.'),
('Java Backend Developer','java',2,['java','sql','docker','git'],['testing'],'Серверні застосунки на Java, транзакції та інтеграція сервісів.'),
('Trainee C# Developer','backend',0,['csharp','git'],['sql','dotnet'],'Стажування з основ C#, колекцій, LINQ та простих консольних застосунків.'),
('EF Core Data Access Engineer','backend',2,['csharp','efcore','sql','aspnet'],['testing','redis'],'Оптимізація ORM, міграції схеми, транзакції та дослідження повільних запитів.'),
('Redis Performance Engineer','microservices',4,['csharp','aspnet','redis','sql','testing'],['docker','rabbitmq'],'Прискорення сервісів за допомогою кешування, інвалідація кешу та вимірювання затримок.'),
('Junior Blazor Developer','blazor',0,['csharp','blazor','git'],['sql','aspnet'],'Розробка компонентів інтерфейсу засобами C#, робота з формами та демонстраційними API.'),
('Windows Business Applications','desktop',1,['csharp','wpf','git'],['sql','testing'],'Підтримка локального Windows-клієнта, обробка документів і настільні бізнес-форми.'),
('Game Tools Programmer','gamedev',3,['csharp','unity','dotnet','testing'],['git'],'Інструменти редактора Unity, серіалізація ресурсів та автоматизація збірки ігор.'),
('Junior Test Automation','qa',0,['csharp','testing','git'],['selenium','sql'],'Початкова автоматизація перевірок, модульні тести й аналіз результатів тестових запусків.'),
('Azure Functions Developer','cloud',2,['csharp','azure','dotnet','sql'],['cicd','testing'],'Безсерверна обробка подій, тригери Azure Functions та інтеграція сховищ.'),
('Junior Data Pipeline Developer','data',0,['sql','python','git'],['etl','csharp'],'Підготовка CSV, очищення даних і прості конвеєри завантаження з контрольними сумами.'),
('Platform Delivery Engineer','devops',2,['docker','cicd','git','azure'],['kubernetes','testing'],'Автоматизація збирання та доставки контейнерних сервісів; підтримка середовищ розробки.'),
('Payments .NET Engineer','backend',4,['csharp','aspnet','sql','testing','rabbitmq'],['docker','redis'],'Платіжні операції, ідемпотентність, облік транзакцій і контроль повторної доставки повідомлень.'),
('Junior Web API Engineer','backend',1,['csharp','aspnet','git','sql'],['efcore','testing'],'Підтримка кінцевих точок HTTP, документація контрактів і реалізація CRUD.'),
('Senior Full Stack React','fullstack',5,['csharp','react','typescript','aspnet','testing'],['azure','docker'],'Архітектура вебпродукту, компоненти клієнта, серверні сервіси й технічні рішення команди.'),
('Frontend Angular Engineer','frontend',2,['angular','typescript','git'],['testing'],'Розробка клієнтських компонентів Angular і доступних форм без обов’язкового C# backend.')]
jobs=[]
for i,(title,track,years,req,nice,desc) in enumerate(specs,1):
 jobs.append(dict(id=f'J{i:02}',title=title,company=f'Навчальна компанія {i:02}',track=track,minYears=years,remote=i%3!=0,required=req,preferred=nice,description=desc))
# Relevant job grades explicitly chosen for each scenario; all unlisted jobs judged 0.
profiles=[
('Початківець backend',0,'Створюю консольні програми C#, вивчаю .NET. Використовую Git та SQL. Шукаю стажування з серверної розробки.',{'J01':3,'J19':3,'J30':2,'J02':1,'J22':1,'J25':1}),
('Web API розробник',2,'Два роки розробляю C# ASP.NET Core REST API. SQL, EF Core, Git, модульні тести. Прагну розвивати серверні сервіси.',{'J02':3,'J20':3,'J30':3,'J01':2,'J03':1,'J04':1,'J12':1,'J29':1}),
('React full stack',3,'C#, ASP.NET Core, React, TypeScript, SQL, Docker. Створюю вебінтерфейси та серверну логіку, інтегрую API.',{'J06':3,'J31':2,'J02':2,'J30':2,'J07':1,'J16':1,'J20':1}),
('Windows інженер',2,'Розробляю настільні програми Windows на C# та WPF. .NET, SQL, Git, MVVM, прив’язування даних.',{'J09':3,'J23':3,'J01':1,'J19':1,'J20':1}),
('Автоматизатор тестів',2,'C#, Selenium, модульні та інтеграційні тести. Git, SQL, CI/CD. Автоматизація тестування вебсервісів.',{'J11':3,'J12':2,'J25':3,'J02':1,'J30':1}),
('Хмарні сервіси',3,'C#, .NET, Azure, Docker, CI/CD, SQL. Обробка подій, Azure Functions, розгортання сервісів у хмарі.',{'J05':3,'J26':3,'J28':2,'J15':2,'J02':1,'J04':1}),
('Junior Blazor',1,'C#, Blazor, Git, SQL. Розробляю компоненти форм для вебкабінету. Потрібна початкова позиція з Blazor.',{'J08':3,'J22':3,'J01':2,'J19':2,'J30':1,'J02':1}),
('Інженер повідомлень',4,'C#, ASP.NET Core, Docker, RabbitMQ, Redis, SQL, тести. Розподілені системи та обробка повідомлень.',{'J04':3,'J21':3,'J29':3,'J03':3,'J02':2,'J20':2,'J05':1}),
('ETL аналітик',2,'SQL, Python, ETL, Git. Очищаю CSV, будую пакетні конвеєри та аналітичні звіти. Знаю основи C#.',{'J13':3,'J14':3,'J27':3,'J17':1,'J20':1}),
('Unity початківець',1,'C#, Unity, Git. Пишу ігрову логіку, налаштовую анімації й фізику. Шукаю роботу над грою.',{'J10':3,'J24':2,'J19':1,'J23':1}),
('Інфраструктура Azure',3,'Azure, Docker, Kubernetes, CI/CD, Git. Автоматизую інфраструктуру та доставку контейнерів. Основи C#.',{'J15':3,'J28':3,'J05':2,'J26':1,'J04':1}),
('Angular full stack',3,'C#, ASP.NET Core, Angular, TypeScript, SQL, тести. Розробляю корпоративні вебкабінети.',{'J07':3,'J32':2,'J02':2,'J30':2,'J06':1,'J08':1,'J31':1}),
('Випускник .NET',0,'Маю навчальні проєкти C#, .NET, SQL і Git. Хочу почати кар’єру розробника серверних API.',{'J01':3,'J19':3,'J30':2,'J02':1,'J22':1,'J25':1}),
('Досвідчений серверний інженер',5,'П’ять років C#, ASP.NET Core, SQL, EF Core, Docker, RabbitMQ, Redis, testing. Проєктую backend і наставляю команду.',{'J03':3,'J04':3,'J21':3,'J29':3,'J02':2,'J20':2,'J05':1,'J30':1}),
('Розробник React та API',2,'Створюю React TypeScript інтерфейси і REST сервіси на C# ASP.NET Core. SQL, Git, тести.',{'J06':3,'J02':2,'J30':2,'J16':2,'J31':1,'J07':1,'J20':1}),
('Настільні бізнес-системи',3,'C#, WPF, MVVM, SQL, .NET, Git, тести. Досвід підтримки Windows-клієнта та локальних бізнес-форм.',{'J09':3,'J23':3,'J20':1,'J02':1,'J01':1}),
('Якість HTTP сервісів',3,'C#, testing, Selenium, ASP.NET Core, CI/CD, Docker. Інтеграційне тестування API та регресія вебінтерфейсу.',{'J12':3,'J11':3,'J25':2,'J02':1,'J04':1,'J30':1}),
('Ігрові інструменти',4,'C#, Unity, .NET, Git, тести. Пишу інструменти редактора, працюю із серіалізацією та профілюванням гри.',{'J24':3,'J10':3,'J09':1,'J23':1,'J19':1})]
resumes=[]; qrels={}
for i,(label,years,text,grades) in enumerate(profiles,1):
 rid=f'R{i:02}'; split='development' if i<=6 else 'validation' if i<=12 else 'test'
 resumes.append(dict(id=rid,label=label,years=years,text=text,split=split)); qrels[rid]={j['id']:grades.get(j['id'],0) for j in jobs}
skills={
'csharp':('C#',['c#','csharp','сі шарп'],'https://learn.microsoft.com/en-us/dotnet/csharp/','Реалізувати консольний аналізатор вакансій з колекціями та LINQ.'),
'dotnet':('.NET',['.net','dotnet'],'https://learn.microsoft.com/en-us/dotnet/','Створити й запустити .NET-проєкт, налаштувати конфігурацію.'),
'aspnet':('ASP.NET Core',['asp.net core','asp.net','aspnet'],'https://learn.microsoft.com/en-us/aspnet/core/','Побудувати HTTP API з валідацією та обробкою помилок.'),
'sql':('SQL',['sql','postgresql','mssql'],'https://learn.microsoft.com/en-us/training/paths/get-started-querying-with-transact-sql/','Написати JOIN, GROUP BY та перевірити план запиту.'),
'efcore':('EF Core',['ef core','entity framework','efcore'],'https://learn.microsoft.com/en-us/ef/core/','Створити модель, міграцію та запит із проєкцією.'),
'git':('Git',['git'],'https://git-scm.com/book/en/v2','Виконати гілку, коміт, злиття та розв’язати навчальний конфлікт.'),
'docker':('Docker',['docker'],'https://docs.docker.com/get-started/','Контейнеризувати API та перевірити запуск із налаштуваннями.'),
'testing':('Тестування',['testing','тести','тестування','тестів','xunit','nunit'],'https://learn.microsoft.com/en-us/dotnet/core/testing/','Покрити бізнес-правила й помилкові запити автоматичними тестами.'),
'react':('React',['react'],'https://react.dev/learn','Створити список вакансій із фільтрами та станом.'),
'angular':('Angular',['angular'],'https://angular.dev/tutorials','Створити компоненти та форму пошуку вакансій.'),
'typescript':('TypeScript',['typescript'],'https://www.typescriptlang.org/docs/','Описати типи запитів та відповідей API без any.'),
'blazor':('Blazor',['blazor'],'https://learn.microsoft.com/en-us/aspnet/core/blazor/','Побудувати компонент форми з валідацією введення.'),
'wpf':('WPF',['wpf','mvvm'],'https://learn.microsoft.com/en-us/dotnet/desktop/wpf/','Створити MVVM-вікно зі зв’язуванням колекції.'),
'unity':('Unity',['unity'],'https://learn.unity.com/','Реалізувати невеликий ігровий сценарій на C#.'),
'selenium':('Selenium',['selenium'],'https://www.selenium.dev/documentation/','Автоматизувати сценарій пошуку й перевірити очікуваний результат.'),
'azure':('Azure',['azure'],'https://learn.microsoft.com/en-us/training/azure/','Розібрати навчальне розгортання API та конфігурацію сервісів.'),
'cicd':('CI/CD',['ci/cd','cicd','github actions'],'https://docs.github.com/en/actions','Налаштувати workflow збирання та тестування.'),
'kubernetes':('Kubernetes',['kubernetes','k8s'],'https://kubernetes.io/docs/tutorials/','Описати deployment і service для навчального контейнера.'),
'rabbitmq':('RabbitMQ',['rabbitmq'],'https://www.rabbitmq.com/tutorials','Написати producer/consumer та перевірити підтвердження повідомлень.'),
'redis':('Redis',['redis'],'https://redis.io/docs/latest/develop/','Реалізувати кеш із TTL та перевірити інвалідацію.'),
'etl':('ETL',['etl'],'https://learn.microsoft.com/en-us/azure/architecture/data-guide/relational-data/etl','Побудувати конвеєр очищення CSV з контрольними агрегаціями.'),
'python':('Python',['python'],'https://docs.python.org/3/tutorial/','Реалізувати обробку таблиці з перевіркою типів.'),
'java':('Java',['java'],'https://dev.java/learn/','Створити типовий сервіс із перевіркою вхідних даних.')}
catalog=[dict(id=k,label=v[0],aliases=v[1],url=v[2],exercise=v[3]) for k,v in skills.items()]
extra={'efcore':['entity framework core','entityframework core','entityframework','efcore','ef-core'],
       'testing':['unit tests','unit testing','integration tests','integration testing','automated tests','automated testing','tests','модульні тести','інтеграційні тести'],
       'cicd':['ci / cd','ci-cd','ci cd','continuous integration','continuous delivery','continuous deployment'],
       'aspnet':['asp net core','aspnet core'], 'typescript':['type script']}
for skill in catalog: skill['aliases']=list(dict.fromkeys(skill['aliases']+extra.get(skill['id'],[])))
def write(name,obj):
 (ROOT/'data'/name).write_text(json.dumps(obj,ensure_ascii=False,indent=2),encoding='utf-8')
write('jobs.json',jobs);write('resumes.json',resumes);write('qrels.json',qrels);write('skills.json',catalog)
write('provenance.json',{'origin':'Author-created synthetic educational scenarios. No actual employers or applicants.','annotation':'Complete author-defined scenario judgments 0–3. Unlisted pairs assigned 0 by author; no independent expert annotation. Not generated from ranker scores.','splits':{'development':'R01–R06','validation':'R07–R12','test':'R13–R18'},'judgments':len(jobs)*len(resumes),'relevanceThreshold':2,'weights':'Fixed a priori; no fit or optimization using test labels.','limitations':'Small synthetic corpus, mostly .NET roles, only 6 test profiles. Not evidence of real-world hiring effectiveness.'})
print(f'Created {len(jobs)} jobs, {len(resumes)} profiles, {len(jobs)*len(resumes)} judgments')
