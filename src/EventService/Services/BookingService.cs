namespace Sprint1;

/// <summary>
/// Класс сервис Booking (бронирования)
/// </summary>
public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IEventService _eventService;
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
    public async Task<Booking> CreateBookingAsync(Guid eventId)
    {
        if (!await _eventService.EventExistsAsync(eventId))
            throw new InvalidOperationException("Невозможно создать бронь по несуществующему событию");

        var booking = new Booking(eventId);
        
        await _bookingRepository.AddAsync(booking);
        
        return booking;
    }
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="bookingId"></param>
    /// <returns></returns>
    public async Task<Booking> GetBookingByIdAsync(Guid bookingId)
    {
        var bookingItem = await _bookingRepository.GetByIdAsync(bookingId);
        return bookingItem != null ? bookingItem : throw new InvalidOperationException("Невозможно получить несуществующую бронь");
    }
}
