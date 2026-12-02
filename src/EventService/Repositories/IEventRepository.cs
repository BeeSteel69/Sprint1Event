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
    Task<IEnumerable<Event>> GetAllAsync();
    /// <summary>
    /// Получить событие по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<Event?> GetByIdAsync(Guid id);
    /// <summary>
    /// Добавить событие
    /// </summary>
    /// <param name="ev"></param>
    /// <returns></returns>
    Task<Event> AddAsync(Event ev);
    /// <summary>
    /// Обновить событие
    /// </summary>
    /// <param name="ev"></param>
    Task<bool> UpdateAsync(Event ev);
    /// <summary>
    /// Удаление события
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<bool> DeleteAsync(Guid id);
}
