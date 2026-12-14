using Microsoft.Extensions.Logging;

namespace Sprint1;

/// <summary>
/// Репозиторий  событий
/// </summary>
public class InMemoryEventRepository(InMemoryStorage storage) : IEventRepository
{
    /// <summary>
    /// Получить все события
    /// </summary>
    /// <returns></returns>
    public async Task<IEnumerable<Event>> GetAllAsync()
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            return storage.Events.ToList();
        }
    }
    /// <summary>
    /// Получить событие по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<Event?> GetByIdAsync(Guid id)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            return storage.Events.FirstOrDefault(e => e.Id == id);
        }
    }
    /// <summary>
    /// Добавление события
    /// </summary>
    /// <param name="ev"></param>
    /// <returns></returns>
    public async Task<Event> AddAsync(Event ev)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            storage.Events.Add(ev);
        }
        return ev;
    }
    /// <summary>
    /// Обновить событие
    /// </summary>
    /// <param name="ev"></param>
    public async Task<bool> UpdateAsync(Event ev)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            var index = storage.Events.FindIndex(e => e.Id == ev.Id);
            if (index == -1) return false;

            storage.Events[index] = ev;
            return true;
        }
    }
    /// <summary>
    /// Удалить событие
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<bool> DeleteAsync(Guid id)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            var @event = storage.Events.FirstOrDefault(e => e.Id == id);
            if (@event == null) return false;

            return storage.Events.Remove(@event);
        }
    }
}