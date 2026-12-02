namespace Sprint1;

/// <summary>
/// Репозиторий  событий
/// </summary>
public class InMemoryEventRepository : IEventRepository
{
    private readonly List<Event> _events = [];

    /// <summary>
    /// Получить все события
    /// </summary>
    /// <returns></returns>
    public async Task<IEnumerable<Event>> GetAllAsync()
    {
        await Task.Delay(1);
        return _events;
    }
    /// <summary>
    /// Получить событие по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<Event?> GetByIdAsync(Guid id)
    {
        await Task.Delay(1);
        return _events.FirstOrDefault(e => e.Id == id);
    }
    /// <summary>
    /// Добавление события
    /// </summary>
    /// <param name="ev"></param>
    /// <returns></returns>
    public async Task<Event> AddAsync(Event ev)
    {
        await Task.Delay(1);
        _events.Add(ev);
        return ev;
    }
    /// <summary>
    /// Обновить событие
    /// </summary>
    /// <param name="ev"></param>
    public async Task<bool> UpdateAsync(Event ev)
    {
        await Task.Delay(1);
        var index = _events.FindIndex(e => e.Id == ev.Id);
        if (index != -1)
        {
            _events[index] = ev;
            return true;
        }
        return false;
    }
    /// <summary>
    /// Удалить событие
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<bool> DeleteAsync(Guid id)
    {
        var ev = await GetByIdAsync(id);
        if (ev == null)
        {
            return false;
        }

        return _events.Remove(ev);
    }
}