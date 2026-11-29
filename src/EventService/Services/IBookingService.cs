namespace Sprint1;

/// <summary>
/// Интерфейс Booking
/// </summary>
public interface IBookingService
{
    /// <summary>
    /// Создание брони
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public Task<Booking> CreateBookingAsync(Guid eventId);
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="bookingId"></param>
    /// <returns></returns>
    public Task<Booking> GetBookingByIdAsync(Guid bookingId);
}
