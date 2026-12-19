# Лабораторна робота №4 — UniversityManagement

**Шкуро Олександра Юріївна, 405-ТН.** Тема: розробка вебсерверів засобами ASP.NET Core.

## Запуск (.NET 8 SDK)
З каталогу з `UniversityManagement.sln`:
```powershell
& "D:\dotnet\dotnet.exe" build UniversityManagement.sln
& "D:\dotnet\dotnet.exe" test UniversityManagement.sln
& "D:\dotnet\dotnet.exe" run --project UniversityManagement.REST
```
Залиште цей термінал відкритим. Swagger: **http://localhost:5084/swagger**.

У другому PowerShell, з того самого каталогу:
```powershell
& "D:\dotnet\dotnet.exe" run --project UniversityManagement.MVC
```
Вебзастосунок: **http://localhost:5085**. Якщо SDK встановлено у PATH, замість `& "D:\dotnet\dotnet.exe"` можна використовувати `dotnet`. Сервери використовують файл `university-lab3.db` з ЛР3, а при відсутності файлу створюють відповідну схему за наявною міграцією. Не потрібні SQL Server або додатковий сервер бази даних. Зупинка: Ctrl+C.

Для роботи з копією даних задайте однаковий абсолютний шлях `$env:UNIVERSITY_DB_PATH = "D:\VM_ISO\university-lab4-test.db"` в обох терміналах (спочатку скопіюйте наявну базу до цього файлу). Без змінної використовується база в корені solution.

## Трирівнева архітектура
1. Presentation: **UniversityManagement.REST** — DTO у Models, контролери, Swagger; **UniversityManagement.MVC** — Razor-представлення та MVC-контролери.
2. Business: **UniversityManagement.Common** — доменні сутності та `ICrudServiceAsync<T>`; `DatabaseCrudServiceAsync<TDomain,TModel>` реалізує контракт і перетворює доменні об'єкти у моделі БД.
3. Data: **UniversityManagement.Infrastructure** — `IRepository<T>` / `IDatabaseRepository<T>`, `EfRepository<T>`, `UniversityManagementContext`, моделі та міграція EF Core.

`AddUniversityData` реєструє DbContext, репозиторії та CRUD-сервіси з життєвим циклом Scoped. Контролери отримують саме `ICrudServiceAsync<T>` через конструктор. `UniversityServices` підтримує старий консольний конструктор та ін'єкцію репозиторіїв для вебзастосунків. API використовує GUID домену; SQLite зберігає int PK. У Course додано необов'язковий InstructorId для надійного зв'язку з викладачем за GUID; для старих консольних клієнтів залишено пошук за однозначним ім'ям. Схема БД не змінена.

## REST API
| Колекція | Методи |
|---|---|
| /api/students | GET, POST |
| /api/teachers | GET, POST |
| /api/courses | GET, POST |
| /api/enrollments | GET, POST |
| /api/{ресурс}/{id} | GET, PUT, DELETE |

GET колекції без параметрів повертає все; `?page=1&amount=2` — пагінація (page від 1; amount від 1 до 100). Якщо вказано лише один параметр, значення іншого за замовчуванням: page=1 або amount=10.
GET: 200, POST: 201 і заголовок Location, PUT/DELETE: 204, некоректна модель чи посилання: 400, запис не знайдено: 404, дублікат/обмеження БД: 409. Ідентифікатор не приймається у POST/PUT body; сервер генерує GUID, при PUT ключ передається у маршруті.
Моделі запису не містять Id, у Course запис передає teacherId (GUID), у Enrollment — studentId, courseId, status. Дату реєстрації призначає сервер, а PUT зберігає початкову дату.

Swagger надає всі 20 CRUD-операцій (5 на кожну сутність). Файл `UniversityManagement.REST/UniversityManagement.REST.http` містить приклади запитів. Статуси Enrollment: Active, Completed, Cancelled.

## Додаткове завдання MVC
Razor генерує HTML на сервері. Контролери Home і Catalog використовують DbContext та моделі ЛР3 для читання даних; Students дозволяє шукати, створювати, змінювати і видаляти студентів із підтвердженням. Запис даних — через той самий CRUD-сервіс, що й API. Форми захищені anti-forgery token. MVC і REST працюють з одним файлом SQLite; списки курсів, викладачів і реєстрацій у MVC доступні для перегляду, їх CRUD реалізовано в REST.

## Перевірка
Після запуску обох серверів можна виконати:
```powershell
python docs/test_lab4_http.py --output lab4-http-results.json
```
Сценарій використовує тільки стандартну бібліотеку Python; створює і прибирає тестові записи. Рекомендовано виконувати його над копією БД. Перевірено 55 HTTP-сценаріїв разом із діями MVC, 15 збережених модульних та інтеграційних тестів ЛР2/ЛР3. `docs/Lab4-http-results.json` — фактичний журнал HTTP-перевірок, `Lab4-Results.pdf` — звіт.

Демонстраційний локальний застосунок без автентифікації та HTTPS; не призначений для публічного розгортання.
