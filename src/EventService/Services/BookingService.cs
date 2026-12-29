using System.Collections.Concurrent;

namespace Sprint1;

/// <summary>
/// Класс сервис Booking (бронирования)
/// </summary>
public class BookingService : IBookingService
{
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> _eventLocks = new();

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
    /// <exception cref="NoAvailableSeatsException"></exception>
    public async Task<Booking> CreateBookingAsync(Guid eventId)
    {
        var semaphore = _eventLocks.GetOrAdd(eventId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync();

        try
        {
            var eventItem = await _eventService.GetEventByIdAsync(eventId);

            if (!eventItem.TryReserveSeats())
            {
                throw new NoAvailableSeatsException("No available seats for this event");
            }

            try
            {
                await _eventService.UpdateEventAsync(eventItem);

                var booking = new Booking(eventId);
                await _bookingRepository.AddAsync(booking);

                return booking;
            }
            catch
            {
                eventItem.ReleaseSeats();
                throw;
            }
        }
        finally
        {
            semaphore.Release();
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