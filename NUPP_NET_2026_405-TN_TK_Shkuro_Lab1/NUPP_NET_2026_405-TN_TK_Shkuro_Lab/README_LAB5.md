# Лабораторна робота №5 — ASP.NET Core Identity

Шкуро Олександра Юріївна, 405-ТН. Проєкт UniversityManagement, .NET 8.

## Реалізація
- Infrastructure: пакет Microsoft.AspNetCore.Identity.EntityFrameworkCore 8.0.32; ApplicationUser успадковується від IdentityUser та містить CreatedAtUtc. Обліковий запис окремий від академічної сутності Student.
- UniversityManagementContext успадковується від IdentityDbContext<ApplicationUser>; міграція AddIdentity створює сім таблиць Identity. Міграції застосовуються при старті.
- REST: AddIdentityApiEndpoints, AddRoles, EntityFrameworkStores, UserManager, RoleManager, MapIdentityApi. Вбудований Bearer-токен Identity непрозорий, захищений Data Protection; це не JWT. Access token діє 15 хвилин, refresh token — 7 днів. Використовуйте Authorization: Bearer <accessToken>.
- Нова реєстрація отримує лише Student; роль не приймається від клієнта. Administrator та Teacher створюються під час старту тільки за явно заданими змінними середовища. Наявні звичайні акаунти не підвищуються автоматично.
- MVC теж захищено: вхід через Identity cookie, перевірка ролей, CSRF-захист POST.
- Паролі хешуються стандартним Identity PasswordHasher; пароль не зберігається у відкритому вигляді.

## Права доступу

| Ресурс | Anonymous | Student | Teacher | Administrator |
|---|---|---|---|---|
| GET /api/courses (список або ID) | 200 | 200 | 200 | 200 |
| POST/PUT/DELETE /api/courses | 401 | 403 | дозволено | дозволено |
| GET /api/teachers | 401 | дозволено | дозволено | дозволено |
| POST/PUT/DELETE /api/teachers | 401 | 403 | 403 | дозволено |
| GET /api/students, /api/enrollments | 401 | 403 | дозволено | дозволено |
| POST/PUT/DELETE /api/students | 401 | 403 | 403 | дозволено |
| POST/PUT/DELETE /api/enrollments | 401 | 403 | дозволено | дозволено |
| GET /auth/me | 401 | дозволено | дозволено | дозволено |

## Запуск на Windows (без Visual Studio)
З кореня рішення:

```powershell
& "D:\dotnet\dotnet.exe" build UniversityManagement.sln
& "D:\dotnet\dotnet.exe" test UniversityManagement.sln
powershell -ExecutionPolicy Bypass -File .\docs\Run-Lab5.ps1
```

Скрипт використовує окрему тимчасову копію навчальної БД, створює випадкові паролі адміністратора та викладача й показує їх лише у локальному PowerShell. Не публікуйте паролі або токени. Відкрити http://127.0.0.1:5245/swagger.

### Swagger
1. POST /auth/register: приклад JSON {"email":"student@example.test","password":"Ваш_власний_пароль_1!"}. Очікується 200.
2. POST /auth/login — той самий JSON, параметри useCookies/useSessionCookies не заповнювати або false. Копіювати лише accessToken з відповіді 200.
3. Натиснути Authorize, вставити accessToken без префікса Bearer, Confirm/Authorize. GET /auth/me — роль Student. GET /api/students — 403.
4. Logout у вікні Authorize, GET /api/students — 401. GET /api/courses — 200.
5. Увійти через /auth/login із локальним адміністратором/викладачем, вставити токен. GET /api/students — 200. Адміністратор може створювати студентів (201).
6. POST /auth/refresh з refreshToken повертає новий accessToken. Не додавайте справжні токени до звіту або Git.

Для автоматичної перевірки: `python docs/test_lab5_http.py --base http://127.0.0.1:5245` з тими самими змінними середовища (використовуйте ізольовану БД). Тести створюють окремий тестовий Identity-акаунт та тимчасові навчальні записи, останні видаляються. Артефакт HTTP-запитів містить замасковані секрети.

## MVC
Попередні сторінки зберігаються. Для локального MVC встановіть ті самі UNIVERSITY_DB_PATH і змінні початкових привілейованих облікових записів, запустіть `dotnet run --project UniversityManagement.MVC`, увійдіть через /Account/Login. Звичайний студент не бачить оцінок інших студентів.

## Обмеження навчальної конфігурації
Хмарне розгортання (додаткове завдання) за погодженням не виконується. Усі наведені у звіті запити виконані локально в ізольованій копії навчальної БД. Підтвердження email вимкнене для демонстрації без поштового сервісу. Для публічного застосунку потрібні HTTPS, підтвердження email, обмеження частоти запитів, резервні копії та безпечне зберігання ключів. Ротація/видалення ролей не відкликає вже виданий access token миттєво (тому короткий строк дії). Не використовувати демонстраційну конфігурацію для справжніх персональних даних.

Документація: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-8.0
