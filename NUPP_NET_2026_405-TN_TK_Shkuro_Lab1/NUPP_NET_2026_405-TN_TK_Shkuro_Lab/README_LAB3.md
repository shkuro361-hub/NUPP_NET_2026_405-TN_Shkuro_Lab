# Лабораторна робота №3 — UniversityManagement

**Шкуро Олександра Юріївна, 405-ТН.** Тема: робота з базами даних у .NET, Entity Framework Core.

## Структура рішення

- `UniversityManagement.Common` — доменні класи з ЛР1, контракти CRUD та IRepository.
- `UniversityManagement.Infrastructure` — Models, DbContext, Fluent API, TPT, міграції EF Core, EfRepository та DatabaseCrudServiceAsync.
- `UniversityManagement.Nosql` — документний репозиторій LiteDB (додаткове завдання).
- `UniversityManagement.Console` — демонстрація роботи із двома базами даних.
- `UniversityManagement.Tests` — 10 тестів ЛР2 та 5 інтеграційних тестів ЛР3.
- `university-lab3.db` — створена та заповнена реляційна SQLite БД.
- `university-lab3-nosql.db` — створена та заповнена документна LiteDB БД.
- `Lab3-Results.pdf` — фактичний вивід консолі, перевірки, ERD та скріншоти переглядача БД.
- `docs` — ERD у SVG та DOT і скрипт перегляду фактичних даних.

## Запуск

Потрібний .NET 8 SDK і доступ до NuGet під час першого відновлення пакетів. Сервер БД не потрібен. Виконати з папки, яка містить UniversityManagement.sln:

```powershell
dotnet restore UniversityManagement.sln
dotnet tool restore
dotnet ef database update --project UniversityManagement.Infrastructure --startup-project UniversityManagement.Infrastructure --context UniversityManagementContext
dotnet build UniversityManagement.sln -c Release
dotnet run --project UniversityManagement.Console -c Release
dotnet test UniversityManagement.sln -c Release
```

У Windows, якщо використовується переносний SDK, виконати перед командами:

```powershell
$env:DOTNET_ROOT = "D:\dotnet"
$env:Path = "D:\dotnet;" + $env:Path
```

Міграцію вже згенеровано командою (повторювати не потрібно):
```powershell
dotnet ef migrations add InitialUniversity --project UniversityManagement.Infrastructure --startup-project UniversityManagement.Infrastructure --context UniversityManagementContext --output-dir Migrations
```
Консоль також викликає Database.MigrateAsync(). Щоб створити чисті тестові БД, передати нові шляхи:
```powershell
dotnet run --project UniversityManagement.Console -c Release -- "test-sqlite.db" "test-nosql.db"
```

## Модель даних

- TPT: UniversityMemberModel — UniversityMembers; StudentModel — Students; TeacherModel — Teachers. Students.Id та Teachers.Id є PK і FK до UniversityMembers.
- 1:1 (Student–StudentProfile): спільний первинний ключ StudentProfiles.StudentId; профіль створюється разом зі студентом.
- 1:N (Teacher–Course): Courses.TeacherId; видалення викладача з курсами заборонено.
- M:N (Student–Course): Enrollments містить два FK та унікальну пару (StudentId, CourseId), має власні Status, EnrolledAt.
- GUID доменної моделі збережено у DomainId (унікальний індекс), у БД використано int PK; IRepository.GetByIdAsync працює з int, CRUD.ReadAsync — з GUID.

Реалізація ЛР2 у пам'яті збережена для її тестів; у ЛР3 консоль використовує новий DatabaseCrudServiceAsync, який реалізує той самий ICrudServiceAsync та працює через EF-репозиторій. Операції створення, оновлення та видалення відразу викликають SaveChangesAsync; явний SaveAsync також виконує збереження. SemaphoreSlim серіалізує доступ до одного DbContext. SQLite використовує асинхронний API EF Core; сам SQLite не підтримує повністю асинхронне файлове I/O.

Для Course доменна модель містить InstructorName; під час запису це ім'я перетворюється на FK TeacherId. Якщо ім'я не знайдено або неоднозначне, CRUD повертає false. Групу 405-ТН та курс 4 у StudentProfile задано як демонстраційні дані. Усі особи та адреси example.com у БД є тестовими записами.

LiteDB — нереляційна документна БД, без окремого сервера. Колекція students містить вкладений масив Courses. Синхронний API LiteDB обгорнуто в Task.Run для сумісності з IRepository. У консольному застосунку документ №1 оновлюється окремо від SQLite (95.5 у SQLite та 96 у LiteDB), щоб незалежно продемонструвати UPDATE; це не синхронізовані БД.

## Повторне отримання скріншотів

Після запуску консоль створює nosql-lab3-export.json з документів, повторно прочитаних із файлу LiteDB. Скрипт `python docs/inspect_database.py` читає SQLite в режимі read-only і цей JSON, формує п'ять HTML-сторінок з фактичними результатами SQL/документами. Відкрити їх у браузері та за потреби зробити власні скріншоти. Для SQLite можна також відкрити university-lab3.db у DB Browser for SQLite.

Зображення в PDF є знімками окремого графічного переглядача на PyQt5, який читає фактичні файли БД (SQLite) та експорт документів, повторно зчитаних з LiteDB. Для повторного отримання цих знімків: `python docs/inspect_database_gui.py screenshots` (потрібен PyQt5). ERD відображає шість прикладних таблиць; службова таблиця __EFMigrationsHistory показана в доказах міграції.
