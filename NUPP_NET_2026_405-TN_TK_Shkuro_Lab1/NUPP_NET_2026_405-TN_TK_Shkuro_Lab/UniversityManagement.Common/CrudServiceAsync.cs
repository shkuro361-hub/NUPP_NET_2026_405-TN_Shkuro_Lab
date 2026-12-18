using System.Collections;
using System.Collections.Concurrent;
using System.Text.Json;

namespace UniversityManagement.Common;

public class CrudServiceAsync<T> : ICrudServiceAsync<T> where T : class, IEntity
{
    private readonly ConcurrentDictionary<Guid, T> _items = new();
    private readonly object _identityLock = new();
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    public string FilePath { get; }

    public CrudServiceAsync(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = Path.GetFullPath(filePath);
    }

    // Операції в пам'яті виконуються атомарно без зайвого Task.Run.
    public Task<bool> CreateAsync(T element)
    {
        ArgumentNullException.ThrowIfNull(element);
        Guid id;
        lock (_identityLock)
        {
            if (element.Id == Guid.Empty)
                element.Id = Guid.NewGuid();
            id = element.Id;
        }
        return Task.FromResult(_items.TryAdd(id, element));
    }

    public Task<T> ReadAsync(Guid id) =>
        _items.TryGetValue(id, out var element)
            ? Task.FromResult(element)
            : Task.FromException<T>(new KeyNotFoundException($"Елемент {id} не знайдено."));

    // Знімок колекції: відтворюваний порядок і безпечне перебирання.
    private T[] Snapshot() => _items.ToArray()
        .OrderBy(pair => pair.Key)
        .Select(pair => pair.Value)
        .ToArray();

    public Task<IEnumerable<T>> ReadAllAsync() =>
        Task.FromResult<IEnumerable<T>>(Snapshot());

    public Task<IEnumerable<T>> ReadAllAsync(int page, int amount)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if (amount < 1) throw new ArgumentOutOfRangeException(nameof(amount));
        var snapshot = Snapshot();
        long offset = (long)(page - 1) * amount;
        return Task.FromResult<IEnumerable<T>>(offset >= snapshot.Length
            ? Array.Empty<T>()
            : snapshot.Skip((int)offset).Take(amount).ToArray());
    }

    // TryUpdate не відновлює об'єкт, якщо його одночасно видалили.
    public Task<bool> UpdateAsync(T element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var id = element.Id;
        while (_items.TryGetValue(id, out var previous))
        {
            if (_items.TryUpdate(id, element, previous))
                return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<bool> RemoveAsync(T element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return Task.FromResult(_items.TryRemove(element.Id, out _));
    }

    // Серіалізація у тимчасовий файл; попередній JSON не пошкодиться
    // у разі помилки запису. Одночасні SaveAsync одного сервісу послідовні.
    public async Task<bool> SaveAsync()
    {
        await _saveGate.WaitAsync().ConfigureAwait(false);
        string? tempPath = null;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            tempPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var options = new JsonSerializerOptions { WriteIndented = true };
            await using (var stream = new FileStream(tempPath, FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, Snapshot(), options)
                    .ConfigureAwait(false);
                await stream.FlushAsync().ConfigureAwait(false);
            }
            File.Move(tempPath, FilePath, overwrite: true);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (JsonException) { return false; }
        catch (NotSupportedException) { return false; }
        finally
        {
            try
            {
                if (tempPath is not null && File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            finally { _saveGate.Release(); }
        }
    }

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Snapshot()).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
