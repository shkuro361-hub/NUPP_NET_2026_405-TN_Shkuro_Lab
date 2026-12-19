using System.Collections;
using Microsoft.EntityFrameworkCore;
using UniversityManagement.Common;
using UniversityManagement.Infrastructure.Models;

namespace UniversityManagement.Infrastructure;

// Реалізація того самого контракту ЛР2, але із репозиторієм замість словника.
public sealed class DatabaseCrudServiceAsync<TDomain, TModel> : ICrudServiceAsync<TDomain>
    where TDomain : class, IEntity
    where TModel : class, IDatabaseEntity
{
    private readonly IDatabaseRepository<TModel> _repository;
    private readonly UniversityManagementContext _context;
    private readonly Func<TDomain, Task<TModel>> _toModel;
    private readonly Func<TModel, TDomain> _toDomain;

    public DatabaseCrudServiceAsync(UniversityManagementContext context,
        IDatabaseRepository<TModel> repository, Func<TDomain, Task<TModel>> toModel,
        Func<TModel, TDomain> toDomain)
    {
        _context = context; _repository = repository;
        _toModel = toModel; _toDomain = toDomain;
    }

    private async Task<TResult> Serialized<TResult>(Func<Task<TResult>> action)
    {
        await _context.OperationGate.WaitAsync().ConfigureAwait(false);
        try { return await action().ConfigureAwait(false); }
        finally { _context.OperationGate.Release(); }
    }

    private async Task<bool> Write(Func<Task<bool>> action)
    {
        return await Serialized(async () =>
        {
            try { return await action().ConfigureAwait(false); }
            catch (DbUpdateException) { _context.ChangeTracker.Clear(); return false; }
            catch (KeyNotFoundException) { _context.ChangeTracker.Clear(); return false; }
        }).ConfigureAwait(false);
    }

    public Task<bool> CreateAsync(TDomain element) => Write(async () =>
    {
        ArgumentNullException.ThrowIfNull(element);
        if (element.Id == Guid.Empty) element.Id = Guid.NewGuid();
        if (await _repository.FindByDomainIdAsync(element.Id).ConfigureAwait(false) is not null)
            return false;
        await _repository.AddAsync(await _toModel(element).ConfigureAwait(false)).ConfigureAwait(false);
        await _repository.SaveChangesAsync().ConfigureAwait(false);
        return true;
    });

    public Task<TDomain> ReadAsync(Guid id) => Serialized(async () =>
    {
        var model = await _repository.FindByDomainIdAsync(id).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Запис {id} не знайдено.");
        return _toDomain(model);
    });

    public Task<IEnumerable<TDomain>> ReadAllAsync() => Serialized<IEnumerable<TDomain>>(async () =>
        (await _repository.GetAllAsync().ConfigureAwait(false)).Select(_toDomain).ToArray());

    public Task<IEnumerable<TDomain>> ReadAllAsync(int page, int amount) =>
        Serialized<IEnumerable<TDomain>>(async () =>
            (await _repository.GetPageAsync(page, amount).ConfigureAwait(false))
                .Select(_toDomain).ToArray());

    public Task<bool> UpdateAsync(TDomain element) => Write(async () =>
    {
        ArgumentNullException.ThrowIfNull(element);
        var stored = await _repository.FindByDomainIdAsync(element.Id).ConfigureAwait(false);
        if (stored is null) return false;
        var model = await _toModel(element).ConfigureAwait(false);
        model.Id = stored.Id;
        await _repository.Update(model).ConfigureAwait(false);
        await _repository.SaveChangesAsync().ConfigureAwait(false);
        return true;
    });

    public Task<bool> RemoveAsync(TDomain element) => Write(async () =>
    {
        ArgumentNullException.ThrowIfNull(element);
        var stored = await _repository.FindByDomainIdAsync(element.Id).ConfigureAwait(false);
        if (stored is null) return false;
        await _repository.Delete(stored).ConfigureAwait(false);
        await _repository.SaveChangesAsync().ConfigureAwait(false);
        return true;
    });

    public Task<bool> SaveAsync() => Write(async () =>
    {
        await _repository.SaveChangesAsync().ConfigureAwait(false);
        return true;
    });

    // Для сумісності з IEnumerable з ЛР2; рекомендується асинхронний ReadAllAsync.
    public IEnumerator<TDomain> GetEnumerator() => ReadAllAsync().GetAwaiter().GetResult().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
