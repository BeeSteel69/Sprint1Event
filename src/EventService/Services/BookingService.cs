namespace Sprint1;

/// <summary>
/// Класс сервис Booking (бронирования)
/// </summary>
public class BookingService :IBookingService
{
    private readonly List<Booking> _bookings = [];
    private readonly object _lock = new();
    /// <summary>
    /// Конструктор
    /// </summary>
    /// <param name="booking"></param>
    public BookingService(List<Booking> booking)
    {
        _bookings = booking;
    }
    /// <summary>
    /// Создать бронь по id события
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public Task<Booking> CreateBookingAsync(Guid eventId)
    {
        var booking = new Booking(eventId);
        lock (_lock)
        {
            _bookings.Add(booking);
        }
        return Task.FromResult(booking);
    }
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="bookingId"></param>
    /// <returns></returns>
    public Task<Booking> GetBookingByIdAsync(Guid bookingId)
    {
        var bookingItem = _bookings.Find(e => e.Id == bookingId);
        return bookingItem != null ? Task.FromResult(bookingItem) : throw new InvalidOperationException("Невозможно получить несуществующую бронь");
    }
}
