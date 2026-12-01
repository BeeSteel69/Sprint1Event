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
    IEnumerable<Booking> GetAll();
    /// <summary>
    /// Получить бронь по id события
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    IEnumerable<Booking> GetByEventId(Guid eventId);
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    Booking? GetById(Guid id);
    /// <summary>
    /// Добавить бронь
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    Booking Add(Booking booking);
    /// <summary>
    /// Обновить событие
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    bool Update(Booking booking);
    /// <summary>
    /// Удалить бронь
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    bool Delete(Guid id);
}