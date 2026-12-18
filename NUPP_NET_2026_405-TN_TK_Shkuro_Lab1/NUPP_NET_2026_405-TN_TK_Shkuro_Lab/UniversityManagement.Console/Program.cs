using System.Globalization;
using System.Text;
using System.Text.Json;
using UniversityManagement.Common;
using UniversityManagement.ConsoleApp;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("=== UniversityManagement | Лабораторна робота №2 ===");

const int count = 1000;
var path = args.Length > 0 ? args[0] : "students-lab2.json";
ICrudServiceAsync<Student> students = new CrudServiceAsync<Student>(path);

// Parallel.For запускає незалежні ітерації, WhenAll чекає всі CRUD-операції.
var operations = new Task<bool>[count];
Parallel.For(0, count, i =>
{
    operations[i] = students.CreateAsync(Student.CreateNew());
});
var created = await Task.WhenAll(operations);
Console.WriteLine($"[CREATE] Створено паралельно: {created.Count(ok => ok)}/{count}");
Console.WriteLine($"[Interlocked] Лічильник Student.CreatedCount: {Student.CreatedCount}");

var all = (await students.ReadAllAsync()).ToArray();
if (all.Length != count || created.Any(ok => !ok))
    throw new InvalidOperationException("Не всі студенти створені.");

Console.WriteLine($"[LINQ] Середній бал: мін. {all.Min(x => x.AverageGrade):F1}; макс. {all.Max(x => x.AverageGrade):F1}; середнє {all.Average(x => x.AverageGrade):F2}");
Console.WriteLine($"[LINQ] Номер студента: мін. {all.Min(x => x.StudentNumber)}; макс. {all.Max(x => x.StudentNumber)}; середнє {all.Average(x => x.StudentNumber):F2}");
Console.WriteLine($"[LINQ] Прохідний бал (>=60): {all.CountPassingStudents()}");

var first = all[0];
var found = await students.ReadAsync(first.Id);
Console.WriteLine($"[READ] Знайдено за ID: {found.StudentNumber}");
Console.WriteLine($"[IEnumerable] Кількість записів через LINQ: {students.Count()}");

// Окремий об'єкт для оновлення (без зміни спільного екземпляра).
var updated = new Student(found.FullName, found.Email, found.StudentNumber,
    found.Speciality, found.AverageGrade) { Id = found.Id, Speciality = "Приклад оновлення" };
bool updateOk = await students.UpdateAsync(updated);
Console.WriteLine($"[UPDATE] Оновлено: {updateOk}; спеціальність: {(await students.ReadAsync(found.Id)).Speciality}");

var temporary = Student.CreateNew();
bool tempCreated = await students.CreateAsync(temporary);
bool removed = await students.RemoveAsync(temporary);
Console.WriteLine($"[REMOVE] Тимчасовий запис додано: {tempCreated}; видалено: {removed}");

var page = (await students.ReadAllAsync(2, 10)).ToArray();
Console.WriteLine($"[PAGINATION] Сторінка 2, розмір 10: {page.Length} записів");
Console.WriteLine($"[PAGINATION] Номери: {string.Join(", ", page.Select(x => x.StudentNumber))}");

var teacher = Teacher.CreateNew();
var course = Course.CreateNew(teacher.FullName);
var enrollment = Enrollment.CreateNew(first.Id, course.Id);
Console.WriteLine($"[CreateNew] Викладач: {teacher.FullName}; досвід: {teacher.YearsOfExperience} р.");
Console.WriteLine($"[CreateNew] Курс: {course.CourseCode}; кредити: {course.Credits}");
Console.WriteLine($"[CreateNew] Запис на курс: {enrollment.Status}; зв'язки коректні: {enrollment.StudentId == first.Id && enrollment.CourseId == course.Id}");

await SynchronizationDemo.RunAsync();
var saves = await Task.WhenAll(students.SaveAsync(), students.SaveAsync());
if (saves.Any(ok => !ok))
    throw new IOException("Не вдалося зберегти JSON.");
Console.WriteLine($"[SAVE] Два одночасні запити: {saves.Count(ok => ok)}/2 успішно");
Console.WriteLine($"[SAVE] Файл: {Path.GetFileName(path)}");

await using var stream = File.OpenRead(path);
var restored = await JsonSerializer.DeserializeAsync<List<Student>>(stream);
bool idsMatch = restored is not null && restored.Count == count
    && restored.Select(s => s.Id).ToHashSet().SetEquals(students.Select(s => s.Id));
Console.WriteLine($"[JSON] Відновлено: {restored?.Count ?? 0}; ідентифікатори збігаються: {idsMatch}");
if (!idsMatch) throw new InvalidDataException("Помилка перевірки JSON.");
Console.WriteLine("=== Демонстрацію завершено ===");
