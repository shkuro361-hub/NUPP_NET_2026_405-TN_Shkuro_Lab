using LiteDB;
using Microsoft.EntityFrameworkCore;
using UniversityManagement.Common;
using UniversityManagement.Infrastructure;
using UniversityManagement.Infrastructure.Models;
using UniversityManagement.Nosql;
using Xunit;

namespace UniversityManagement.Tests;

public sealed class DatabaseRepositoryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private string SqlitePath => Path.Combine(_directory, "test.db");

    private async Task<UniversityManagementContext> OpenAsync()
    {
        Directory.CreateDirectory(_directory);
        UniversityManagementContext context = new(UniversityManagementContext.Options(SqlitePath));
        await context.Database.MigrateAsync();
        return context;
    }

    private static Student NewStudent(int number) =>
        new($"Студент {number}", $"s{number}@example.com", number, "Комп'ютерні науки", 80);

    [Fact]
    public async Task Migration_CreatesSchemaAndStudentProfile()
    {
        await using var context = await OpenAsync();
        var service = new UniversityServices(context).Students;
        var student = NewStudent(1);
        Assert.True(await service.CreateAsync(student));
        Assert.NotEmpty(await context.Database.GetAppliedMigrationsAsync());
        var profile = await context.StudentProfiles.Include(x => x.Student).SingleAsync();
        Assert.Equal(student.Id, profile.Student.DomainId);
        Assert.Equal(profile.StudentId, profile.Student.Id);
    }

    [Fact]
    public async Task Crud_UsesGuid_IntRepositoryAndPersistsToDisk()
    {
        var student = NewStudent(2);
        await using (var context = await OpenAsync())
        {
            var service = new UniversityServices(context).Students;
            Assert.True(await service.CreateAsync(student));
            Assert.False(await service.CreateAsync(student));
            var entity = await context.Students.SingleAsync();
            var repository = new EfRepository<StudentModel>(context);
            Assert.Equal(student.Id, (await repository.GetByIdAsync(entity.Id)).DomainId);
            student.AverageGrade = 99;
            Assert.True(await service.UpdateAsync(student));
            Assert.True(await service.SaveAsync());
        }
        await using (var context = await OpenAsync())
        {
            var service = new UniversityServices(context).Students;
            Assert.Equal(99.0, (await service.ReadAsync(student.Id)).AverageGrade);
            Assert.True(await service.RemoveAsync(student));
            Assert.Empty(await context.StudentProfiles.ToListAsync());
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.ReadAsync(student.Id));
        }
    }

    [Fact]
    public async Task Pagination_AndConcurrentOperations_AreCorrect()
    {
        await using var context = await OpenAsync();
        var service = new UniversityServices(context).Students;
        var entries = Enumerable.Range(1, 10).Select(NewStudent).ToArray();
        Assert.All(await Task.WhenAll(entries.Select(service.CreateAsync)), Assert.True);
        Assert.Equal(4, (await service.ReadAllAsync(1, 4)).Count());
        Assert.Equal(2, (await service.ReadAllAsync(3, 4)).Count());
        Assert.Empty(await service.ReadAllAsync(4, 4));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.ReadAllAsync(0, 4));
    }

    [Fact]
    public async Task Relationships_EnforceForeignKeysAndUniqueEnrollment()
    {
        await using var context = await OpenAsync();
        var services = new UniversityServices(context);
        var student = NewStudent(1);
        var other = NewStudent(2);
        var teacher = new Teacher("Викладач", "teacher@example.com", "КН", "Доцент", 10);
        var course = new Course("Бази даних", "CS-1", 5, teacher.FullName);
        var otherCourse = new Course("Програмування", "CS-2", 6, teacher.FullName);
        Assert.False(await services.Courses.CreateAsync(course)); // FK ще відсутній
        Assert.True(await services.Teachers.CreateAsync(teacher));
        Assert.True(await services.Courses.CreateAsync(course));
        Assert.True(await services.Courses.CreateAsync(otherCourse));
        Assert.True(await services.Students.CreateAsync(student));
        Assert.True(await services.Students.CreateAsync(other));
        Assert.False(await services.Enrollments.CreateAsync(new Enrollment(Guid.NewGuid(), course.Id)));
        Assert.True(await services.Enrollments.CreateAsync(new Enrollment(student.Id, course.Id)));
        Assert.True(await services.Enrollments.CreateAsync(new Enrollment(student.Id, otherCourse.Id)));
        Assert.True(await services.Enrollments.CreateAsync(new Enrollment(other.Id, course.Id)));
        Assert.False(await services.Enrollments.CreateAsync(new Enrollment(student.Id, course.Id)));
        Assert.Equal(3, await context.Enrollments.CountAsync());
        Assert.Equal(2, await context.Courses.CountAsync(x => x.Teacher.FullName == teacher.FullName));
        Assert.Equal(2, await context.Enrollments.CountAsync(x => x.Student.DomainId == student.Id));
        Assert.False(await services.Teachers.RemoveAsync(teacher)); // Restrict
        Assert.Equal(1, await context.Teachers.CountAsync());
    }

    [Fact]
    public async Task NoSql_CrudAndReopen_PreserveDocumentArray()
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, "test-nosql.db");
        using (var database = new LiteDatabase(path))
        {
            IRepository<StudentDocument> repository = new LiteDbRepository<StudentDocument>(database, "students");
            var document = new StudentDocument { Id = 1, FullName = "Студент", Courses = new[] { "Бази даних", ".NET" } };
            await repository.AddAsync(document);
            document.AverageGrade = 90;
            await repository.Update(document);
        }
        using (var database = new LiteDatabase(path))
        {
            IRepository<StudentDocument> repository = new LiteDbRepository<StudentDocument>(database, "students");
            var document = await repository.GetByIdAsync(1);
            Assert.Equal(90.0, document.AverageGrade);
            Assert.Equal(2, document.Courses.Length);
            await repository.Delete(document);
            Assert.Empty(await repository.GetAllAsync());
        }
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}
