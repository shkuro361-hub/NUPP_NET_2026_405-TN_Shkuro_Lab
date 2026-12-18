using System.Collections;
using System.Text.Json;
using UniversityManagement.Common;
using Xunit;

namespace UniversityManagement.Tests;

public class CrudServiceAsyncTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private CrudServiceAsync<Student> NewService() => new(Path.Combine(_directory, "students.json"));

    [Fact]
    public async Task CreateAndRead_ReturnStoredStudent()
    {
        var service = NewService();
        var student = Student.CreateNew();
        Assert.True(await service.CreateAsync(student));
        Assert.Same(student, await service.ReadAsync(student.Id));
        Assert.False(await service.CreateAsync(student));
    }

    [Fact]
    public async Task MissingRead_ThrowsKeyNotFound()
    {
        var service = NewService();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.ReadAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateAndRemove_ReturnExpectedResults()
    {
        var service = NewService();
        var student = Student.CreateNew();
        Assert.False(await service.UpdateAsync(student));
        Assert.False(await service.RemoveAsync(student));
        Assert.True(await service.CreateAsync(student));
        var replacement = Student.CreateNew();
        replacement.Id = student.Id;
        replacement.AverageGrade = 99;
        Assert.True(await service.UpdateAsync(replacement));
        Assert.Equal(99.0, (await service.ReadAsync(student.Id)).AverageGrade);
        Assert.True(await service.RemoveAsync(replacement));
        Assert.False(await service.RemoveAsync(replacement));
        Assert.False(await service.UpdateAsync(replacement));
        Assert.Empty(await service.ReadAllAsync());
    }

    [Fact]
    public async Task Pagination_OrdersAndHandlesLastAndEmptyPages()
    {
        var service = NewService();
        for (int i = 0; i < 23; i++)
            Assert.True(await service.CreateAsync(Student.CreateNew()));
        var all = (await service.ReadAllAsync()).ToArray();
        Assert.Equal(all.Select(x => x.Id).OrderBy(id => id), all.Select(x => x.Id));
        Assert.Equal(all.Skip(10).Take(10), await service.ReadAllAsync(2, 10));
        Assert.Equal(3, (await service.ReadAllAsync(3, 10)).Count());
        Assert.Empty(await service.ReadAllAsync(4, 10));
        Assert.Empty(await service.ReadAllAsync(int.MaxValue, int.MaxValue));
    }

    [Fact]
    public async Task Pagination_RejectsInvalidInputs()
    {
        var service = NewService();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.ReadAllAsync(0, 10));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.ReadAllAsync(1, 0));
    }

    [Fact]
    public async Task Enumerable_ReturnsIndependentMembershipSnapshot()
    {
        var service = NewService();
        var first = Student.CreateNew();
        await service.CreateAsync(first);
        var snapshot = await service.ReadAllAsync();
        await service.CreateAsync(Student.CreateNew());
        Assert.Single(snapshot);
        Assert.Equal(2, service.Count());
        Assert.Equal(2, ((IEnumerable)service).Cast<Student>().Count());
    }

    [Fact]
    public async Task ParallelCreation_StoresAllUniqueStudents()
    {
        var service = NewService();
        var results = new Task<bool>[1000];
        Parallel.For(0, results.Length, i =>
            results[i] = service.CreateAsync(Student.CreateNew()));
        Assert.All(await Task.WhenAll(results), result => Assert.True(result));
        Assert.Equal(1000, service.Count());
        Assert.Equal(1000, service.Select(s => s.Id).Distinct().Count());
        Assert.Equal(1000, service.Select(s => s.StudentNumber).Distinct().Count());
    }

    [Fact]
    public async Task ParallelDuplicate_OnlyOneInsertSucceeds()
    {
        var service = NewService();
        var student = Student.CreateNew();
        student.Id = Guid.Empty;
        var results = new Task<bool>[100];
        Parallel.For(0, results.Length, i => results[i] = service.CreateAsync(student));
        Assert.Single(await Task.WhenAll(results), x => x);
        Assert.NotEqual(Guid.Empty, student.Id);
        Assert.Single(service);
    }

    [Fact]
    public async Task ConcurrentSaves_ProduceValidCompleteJson()
    {
        var service = NewService();
        for (int i = 0; i < 100; i++)
            await service.CreateAsync(Student.CreateNew());
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => service.SaveAsync())), result => Assert.True(result));
        var restored = JsonSerializer.Deserialize<List<Student>>(
            await File.ReadAllTextAsync(service.FilePath));
        Assert.NotNull(restored);
        Assert.Equal(service.Select(x => x.Id), restored.Select(x => x.Id));
        Assert.Equal(service.Select(x => x.AverageGrade), restored.Select(x => x.AverageGrade));
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task Save_WhenDestinationIsDirectory_ReturnsFalse()
    {
        var path = Path.Combine(_directory, "destination");
        Directory.CreateDirectory(path);
        var service = new CrudServiceAsync<Student>(path);
        await service.CreateAsync(Student.CreateNew());
        Assert.False(await service.SaveAsync());
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }
}
