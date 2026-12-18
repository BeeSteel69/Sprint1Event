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
    Task<PaginatedResult<Event>> GetAllEventsAsync(string? title, DateTime? from, DateTime? to, int page, int pageSize);

    /// <summary>
    /// Получить событие по ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<Event> GetEventByIdAsync(Guid id);

    /// <summary>
    /// Создать событие через Dto
    /// </summary>
    /// <param name="eventDto"></param>
    Task<EventInfo> CreateEventAsync(EventDto eventDto);
    /// <summary>
    /// Обновить (внутренняя системная операция)
    /// </summary>
    /// <param name="eventItem"></param>
    /// <returns></returns>
    Task UpdateEventAsync(Event eventItem);

    /// <summary>
    /// Обновить событие через Dto
    /// </summary>
    /// <param name="id"></param>
    /// <param name="eventDto"></param>
    Task<EventInfo> UpdateEventAsync(Guid id, EventDto eventDto);

    /// <summary>
    /// Удалить событие
    /// </summary>int
    /// <param name="id"></param>
    Task<bool> DeleteEventAsync(Guid id);
    /// <summary>
    /// Проверка существования события
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<bool> EventExistsAsync(Guid id);
}
