namespace Sprint1;

/// <summary>
/// Класс сервис Booking (бронирования)
/// </summary>
public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IEventService _eventService;
    private readonly object _lock = new();
    /// <summary>
    /// Конструктор
    /// </summary>
    public BookingService(IBookingRepository bookingRepository, IEventService eventService)
    {
        _bookingRepository = bookingRepository;
        _eventService = eventService;
    }
    /// <summary>
    /// Создать бронь по id события
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public Task<Booking> CreateBookingAsync(Guid eventId)
    {
        if (!_eventService.EventExists(eventId))
            throw new InvalidOperationException("Невозможно создать бронь по несуществующему событию");

        var booking = new Booking(eventId);
        lock (_lock)
        {
            _bookingRepository.Add(booking);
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
        var bookingItem = _bookingRepository.GetById(bookingId);
        return bookingItem != null ? Task.FromResult(bookingItem) : throw new InvalidOperationException("Невозможно получить несуществующую бронь");
    }
}
