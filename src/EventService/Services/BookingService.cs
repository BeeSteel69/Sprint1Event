namespace Sprint1;

/// <summary>
/// Класс сервис Booking (бронирования)
/// </summary>
public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IEventService _eventService;

    private static readonly object _bookingLock = new();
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
    /// <exception cref="NoAvailableSeatsException"></exception>
    public Task<Booking> CreateBookingAsync(Guid eventId)
    {
        lock (_bookingLock)
        {
            var eventItem = _eventService.GetEventByIdAsync(eventId).GetAwaiter().GetResult();

            if (!eventItem.TryReserveSeats())
            {
                throw new NoAvailableSeatsException("No available seats for this event");
            }

            _eventService.UpdateEventAsync(eventItem).GetAwaiter().GetResult();

            var booking = new Booking(eventId);

            _bookingRepository.AddAsync(booking).GetAwaiter().GetResult();

            return Task.FromResult(booking);
        }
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
