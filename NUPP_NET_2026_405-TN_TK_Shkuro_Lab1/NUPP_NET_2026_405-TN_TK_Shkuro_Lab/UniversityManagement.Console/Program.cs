using System.Globalization;
using System.Text;
using System.Text.Json;
using LiteDB;
using Microsoft.EntityFrameworkCore;
using UniversityManagement.Common;
using UniversityManagement.Infrastructure;
using UniversityManagement.Infrastructure.Models;
using UniversityManagement.Nosql;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("=== UniversityManagement | Лабораторна робота №3 ===");

var sqlitePath = Path.GetFullPath(args.Length > 0 ? args[0] : "university-lab3.db");
var noSqlPath = Path.GetFullPath(args.Length > 1 ? args[1] : "university-lab3-nosql.db");

static Guid DemoId(int number) => Guid.Parse($"00000000-0000-4000-8000-{number:D12}");
static void Verify(bool result, string message)
{
    if (!result) throw new InvalidOperationException(message);
}

static async Task Ensure<T>(ICrudServiceAsync<T> service, T entity) where T : class, IEntity
{
    try { _ = await service.ReadAsync(entity.Id); }
    catch (KeyNotFoundException)
    {
        Verify(await service.CreateAsync(entity), $"Не вдалося додати {typeof(T).Name}.");
    }
}

var teachers = new[]
{
    new Teacher("Ірина Коваленко", "teacher1@example.com", "Комп'ютерні науки", "Доцент", 12) { Id = DemoId(101) },
    new Teacher("Олег Мельник", "teacher2@example.com", "Інженерія ПЗ", "Асистент", 6) { Id = DemoId(102) }
};
var students = new[]
{
    new Student("Олена Коваль", "student1@example.com", 40501, "Комп'ютерні науки", 91.5) { Id = DemoId(201) },
    new Student("Андрій Петренко", "student2@example.com", 40502, "Комп'ютерні науки", 78.0) { Id = DemoId(202) },
    new Student("Марія Бондар", "student3@example.com", 40503, "Інженерія ПЗ", 88.0) { Id = DemoId(203) }
};
var courses = new[]
{
    new Course("Бази даних", "CS-301", 5, teachers[0].FullName) { Id = DemoId(301) },
    new Course("Програмування .NET", "CS-302", 6, teachers[0].FullName) { Id = DemoId(302) },
    new Course("Проєктування ІС", "CS-303", 4, teachers[1].FullName) { Id = DemoId(303) }
};
var enrollments = new[]
{
    new Enrollment(students[0].Id, courses[0].Id) { Id = DemoId(401) },
    new Enrollment(students[0].Id, courses[1].Id) { Id = DemoId(402) },
    new Enrollment(students[1].Id, courses[0].Id) { Id = DemoId(403) },
    new Enrollment(students[1].Id, courses[2].Id) { Id = DemoId(404) },
    new Enrollment(students[2].Id, courses[1].Id, "Completed") { Id = DemoId(405) }
};
foreach (var enrollment in enrollments)
    enrollment.EnrolledAt = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

await using (var context = new UniversityManagementContext(UniversityManagementContext.Options(sqlitePath)))
{
    // Міграція застосовується до реальної SQLite БД, не EnsureCreated.
    await context.Database.MigrateAsync();
    Console.WriteLine($"[EF Core] Міграції застосовано: {string.Join(", ", await context.Database.GetAppliedMigrationsAsync())}");
    Console.WriteLine($"[SQLite] Файл: {Path.GetFileName(sqlitePath)}");
    var services = new UniversityServices(context);

    foreach (var teacher in teachers) await Ensure(services.Teachers, teacher);
    foreach (var student in students) await Ensure(services.Students, student);
    foreach (var course in courses) await Ensure(services.Courses, course);
    foreach (var enrollment in enrollments) await Ensure(services.Enrollments, enrollment);
    Console.WriteLine($"[CREATE] Студенти: {(await services.Students.ReadAllAsync()).Count()}; викладачі: {(await services.Teachers.ReadAllAsync()).Count()}; курси: {(await services.Courses.ReadAllAsync()).Count()}; записи: {(await services.Enrollments.ReadAllAsync()).Count()}");

    var first = await services.Students.ReadAsync(students[0].Id);
    Console.WriteLine($"[READ] Знайдено за GUID: {first.FullName}; номер: {first.StudentNumber}");
    first.AverageGrade = 95.5;
    Verify(await services.Students.UpdateAsync(first), "Помилка UPDATE");
    Console.WriteLine($"[UPDATE] Новий середній бал: {(await services.Students.ReadAsync(first.Id)).AverageGrade:F1}");

    var temporary = new Student("Тимчасовий запис", "temp@example.com", 49999, "Тест", 60)
        { Id = DemoId(999) };
    // Якщо попередній запуск обірвався, прибираємо його тимчасовий запис.
    await services.Students.RemoveAsync(temporary);
    Verify(await services.Students.CreateAsync(temporary), "Помилка CREATE");
    Verify(await services.Students.RemoveAsync(temporary), "Помилка DELETE");
    Console.WriteLine("[DELETE] Тимчасового студента та його профіль видалено.");

    var page = (await services.Students.ReadAllAsync(1, 2)).ToArray();
    Console.WriteLine($"[PAGINATION] Сторінка 1: {page.Length}; номери: {string.Join(", ", page.Select(x => x.StudentNumber))}");
    Console.WriteLine($"[REPOSITORY] Пошук за int PK: {(await new EfRepository<StudentModel>(context).GetByIdAsync((await context.Students.OrderBy(x => x.Id).FirstAsync()).Id)).FullName}");
    Console.WriteLine($"[1:1] Студенти / профілі: {await context.Students.CountAsync()} / {await context.StudentProfiles.CountAsync()}");
    var courseCounts = await context.Teachers.OrderBy(x => x.Id)
        .Select(x => new { x.FullName, Count = x.Courses.Count }).ToListAsync();
    foreach (var item in courseCounts) Console.WriteLine($"[1:N] {item.FullName}: курсів {item.Count}");
    var studentCourses = await context.Enrollments
        .Select(x => new { Student = x.Student.FullName, Course = x.Course.Title })
        .OrderBy(x => x.Student).ThenBy(x => x.Course).ToListAsync();
    foreach (var item in studentCourses) Console.WriteLine($"[M:N] {item.Student} -> {item.Course}");
    Verify(await services.Students.SaveAsync(), "Помилка SaveAsync");
    Console.WriteLine("[SAVE] Зміни збережено через EF Core.");
}

await using (var reopened = new UniversityManagementContext(UniversityManagementContext.Options(sqlitePath)))
{
    var service = new UniversityServices(reopened).Students;
    var restored = await service.ReadAsync(students[0].Id);
    Verify(restored.AverageGrade == 95.5, "Не відновлено оновлену оцінку.");
    Console.WriteLine($"[REOPEN SQLite] Студентів: {(await service.ReadAllAsync()).Count()}; бал: {restored.AverageGrade:F1}");
}

using (var database = new LiteDatabase(noSqlPath))
{
    IRepository<StudentDocument> repository = new LiteDbRepository<StudentDocument>(database, "students");
    var documents = students.Select((student, i) => new StudentDocument
    {
        Id = i + 1, DomainId = student.Id, FullName = student.FullName,
        StudentNumber = student.StudentNumber, Speciality = student.Speciality,
        AverageGrade = i == 0 ? 95.5 : student.AverageGrade,
        Courses = enrollments.Where(e => e.StudentId == student.Id)
            .Select(e => courses.Single(c => c.Id == e.CourseId).Title).ToArray()
    }).ToArray();

    foreach (var doc in documents)
    {
        try { await repository.GetByIdAsync(doc.Id); await repository.Update(doc); }
        catch (KeyNotFoundException) { await repository.AddAsync(doc); }
    }
    var doc1 = await repository.GetByIdAsync(1);
    doc1.AverageGrade = 96;
    await repository.Update(doc1);
    var temporary = new StudentDocument { Id = 999, FullName = "Тимчасовий документ" };
    try { await repository.GetByIdAsync(999); await repository.Delete(temporary); }
    catch (KeyNotFoundException) { }
    await repository.AddAsync(temporary);
    await repository.Delete(temporary);
    Console.WriteLine($"[LiteDB] Документів: {(await repository.GetAllAsync()).Count()}; CRUD виконано.");
}
using (var reopened = new LiteDatabase(noSqlPath))
{
    IRepository<StudentDocument> repository = new LiteDbRepository<StudentDocument>(reopened, "students");
    var documents = (await repository.GetAllAsync()).OrderBy(x => x.Id).ToArray();
    Verify(documents.Length == 3 && documents[0].AverageGrade == 96, "Помилка відновлення NoSQL.");
    Console.WriteLine($"[REOPEN LiteDB] {Path.GetFileName(noSqlPath)}; документів: {documents.Length}; бал документа 1: {documents[0].AverageGrade:F1}");
    // Фактичні документи для повторюваної перевірки та скріншотів.
    await File.WriteAllTextAsync("nosql-lab3-export.json",
        System.Text.Json.JsonSerializer.Serialize(documents, new JsonSerializerOptions
        { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
}
Console.WriteLine("=== Демонстрацію завершено ===");
