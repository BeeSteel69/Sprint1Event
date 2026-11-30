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
    public IEnumerable<Event> GetAll() => _events;
    /// <summary>
    /// Получить событие по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public Event? GetById(Guid id) => _events.FirstOrDefault(e => e.Id == id);
    /// <summary>
    /// Добавление события
    /// </summary>
    /// <param name="ev"></param>
    /// <returns></returns>
    public Event Add(Event ev)
    {
        _events.Add(ev);
        return ev;
    }
    /// <summary>
    /// Обновить событие
    /// </summary>
    /// <param name="ev"></param>
    public void Update(Event ev)
    {
        var index = _events.FindIndex(e => e.Id == ev.Id);
        if (index != -1)
        {
            _events[index] = ev;
        }
    }
    /// <summary>
    /// Удалить событие
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public bool Delete(Guid id)
    {
        var ev = GetById(id);
        if (ev == null)
        {
            return false;
        }

        return _events.Remove(ev);
    }
}