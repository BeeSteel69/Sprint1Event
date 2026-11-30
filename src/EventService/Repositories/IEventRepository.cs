namespace Sprint1;

/// <summary>
/// Интерфейс репозитория событий
/// </summary>
public interface IEventRepository
{
    /// <summary>
    /// Получить все события
    /// </summary>
    /// <returns></returns>
    IEnumerable<Event> GetAll();
    /// <summary>
    /// Получить событие по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Event? GetById(Guid id);
    /// <summary>
    /// Добавить событие
    /// </summary>
    /// <param name="ev"></param>
    /// <returns></returns>
    Event Add(Event ev);
    /// <summary>
    /// Обновить событие
    /// </summary>
    /// <param name="ev"></param>
    void Update(Event ev);
    /// <summary>
    /// Удаление события
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    bool Delete(Guid id);
}
