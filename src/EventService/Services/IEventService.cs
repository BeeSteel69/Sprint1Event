namespace Sprint1;

/// <summary>
/// Интерфейс Event
/// </summary>
public interface IEventService
{
    /// <summary>
    /// Получить все события
    /// </summary>
    /// <returns></returns>
    PaginatedResult<Event> GetAllEvents(string? title, DateTime? from, DateTime? to, int page, int pageSize);

    /// <summary>
    /// Получить событие по ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Event GetEventById(Guid id);

    /// <summary>
    /// Создать событие через Dto
    /// </summary>
    /// <param name="eventDto"></param>
    Event CreateEvent(EventDto eventDto);

    /// <summary>
    /// Обновить событие через Dto
    /// </summary>
    /// <param name="id"></param>
    /// <param name="eventDto"></param>
    Event UpdateEvent(Guid id, EventDto eventDto);

    /// <summary>
    /// Удалить событие
    /// </summary>int
    /// <param name="id"></param>
    bool DeleteEvent(Guid id);
    /// <summary>
    /// Проверка существования события
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    bool EventExists(Guid id);
}
