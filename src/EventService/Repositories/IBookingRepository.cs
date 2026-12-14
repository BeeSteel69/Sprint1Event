namespace Sprint1;

/// <summary>
/// Интерфейс репозитория броней
/// </summary>
public interface IBookingRepository
{
    /// <summary>
    /// Получить все брони
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<Booking>> GetAllAsync();
    /// <summary>
    /// Получить бронь по id события
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    Task<IEnumerable<Booking>> GetByEventIdAsync(Guid eventId);
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<Booking?> GetByIdAsync(Guid id);
    /// <summary>
    /// Добавить бронь
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    Task<Booking> AddAsync(Booking booking);
    /// <summary>
    /// Обновить событие
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    Task<bool> UpdateAsync(Booking booking);
    /// <summary>
    /// Удалить бронь
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Task<bool> DeleteAsync(Guid id);
}