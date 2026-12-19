using Microsoft.EntityFrameworkCore;
using UniversityManagement.Common;
using UniversityManagement.Infrastructure.Models;

namespace UniversityManagement.Infrastructure;

// Репозиторій із додатковими операціями для доменних GUID та пагінації.
public interface IDatabaseRepository<T> : IRepository<T> where T : class, IDatabaseEntity
{
    Task<T?> FindByDomainIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetPageAsync(int page, int amount);
    Task SaveChangesAsync();
}

public sealed class EfRepository<T> : IDatabaseRepository<T> where T : class, IDatabaseEntity
{
    private readonly UniversityManagementContext _context;
    public EfRepository(UniversityManagementContext context) => _context = context;

    // Завантажуємо навігації, потрібні при перетворенні в доменні об'єкти.
    private IQueryable<T> Query()
    {
        if (typeof(T) == typeof(EnrollmentModel))
            return (IQueryable<T>)(object)_context.Enrollments.AsNoTracking()
                .Include(x => x.Student).Include(x => x.Course);
        if (typeof(T) == typeof(CourseModel))
            return (IQueryable<T>)(object)_context.Courses.AsNoTracking()
                .Include(x => x.Teacher);
        return _context.Set<T>().AsNoTracking();
    }

    public async Task<T> GetByIdAsync(int id) =>
        await Query().SingleOrDefaultAsync(x => x.Id == id).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Запис {id} не знайдено.");

    public async Task<T?> FindByDomainIdAsync(Guid id) =>
        await Query().SingleOrDefaultAsync(x => x.DomainId == id).ConfigureAwait(false);

    public async Task<IEnumerable<T>> GetAllAsync() =>
        await Query().OrderBy(x => x.Id).ToListAsync().ConfigureAwait(false);

    public async Task<IReadOnlyList<T>> GetPageAsync(int page, int amount)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if (amount < 1) throw new ArgumentOutOfRangeException(nameof(amount));
        long offset = (long)(page - 1) * amount;
        if (offset > int.MaxValue) return Array.Empty<T>();
        return await Query().OrderBy(x => x.Id).Skip((int)offset).Take(amount)
            .ToListAsync().ConfigureAwait(false);
    }

    public async Task AddAsync(T entity) =>
        await _context.Set<T>().AddAsync(entity).ConfigureAwait(false);

    public async Task Update(T entity)
    {
        T? tracked = await _context.Set<T>().FindAsync(entity.Id).ConfigureAwait(false);
        if (tracked is null) throw new KeyNotFoundException($"Запис {entity.Id} не знайдено.");
        // Оновлюємо скалярні поля, не додаючи повторно навігаційні об'єкти.
        _context.Entry(tracked).CurrentValues.SetValues(entity);
    }

    public async Task Delete(T entity)
    {
        T? tracked = await _context.Set<T>().FindAsync(entity.Id).ConfigureAwait(false);
        if (tracked is null) throw new KeyNotFoundException($"Запис {entity.Id} не знайдено.");
        _context.Remove(tracked);
    }

    public async Task SaveChangesAsync()
    {
        try { await _context.SaveChangesAsync().ConfigureAwait(false); }
        finally { _context.ChangeTracker.Clear(); }
    }
}
