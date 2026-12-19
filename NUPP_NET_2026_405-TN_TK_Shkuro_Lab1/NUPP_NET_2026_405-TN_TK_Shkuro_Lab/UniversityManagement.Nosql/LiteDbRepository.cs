using LiteDB;
using UniversityManagement.Common;

namespace UniversityManagement.Nosql;

// LiteDB є вбудованою документною NoSQL БД. API синхронний;
// Task.Run надає асинхронний контракт без блокування потоку виклику.
public sealed class LiteDbRepository<T> : IRepository<T> where T : class
{
    private readonly ILiteCollection<T> _collection;
    private readonly BsonMapper _mapper;
    public LiteDbRepository(LiteDatabase database, string collectionName)
    {
        _collection = database.GetCollection<T>(collectionName);
        _mapper = database.Mapper;
    }

    public Task<T> GetByIdAsync(int id) => Task.Run(() =>
        _collection.FindById(id) ?? throw new KeyNotFoundException($"Документ {id} не знайдено."));

    public Task<IEnumerable<T>> GetAllAsync() => Task.Run<IEnumerable<T>>(() =>
        _collection.FindAll().ToArray());

    public Task AddAsync(T entity) => Task.Run(() => { _collection.Insert(entity); });
    public Task Update(T entity) => Task.Run(() =>
    {
        if (!_collection.Update(entity)) throw new KeyNotFoundException("Документ не знайдено.");
    });
    public Task Delete(T entity) => Task.Run(() =>
    {
        if (!_collection.Delete(_mapper.ToDocument(entity)["_id"]))
            throw new KeyNotFoundException("Документ не знайдено.");
    });
}

public class StudentDocument
{
    [BsonId]
    public int Id { get; set; }
    public Guid DomainId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int StudentNumber { get; set; }
    public double AverageGrade { get; set; }
    public string Speciality { get; set; } = string.Empty;
    public string[] Courses { get; set; } = Array.Empty<string>();
}
