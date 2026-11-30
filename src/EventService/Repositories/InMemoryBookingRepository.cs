namespace Sprint1;

/// <summary>
/// Репозиторий броней
/// </summary>
public class InMemoryBookingRepository : IBookingRepository
{
    private readonly List<Booking> _bookings = [];

    /// <summary>
    /// Получиить все брони
    /// </summary>
    /// <returns></returns>
    public IEnumerable<Booking> GetAll() => _bookings;
    /// <summary>
    /// Получить бронь по id события 
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public IEnumerable<Booking> GetByEventId(Guid eventId) =>
        _bookings.Where(b => b.EventId == eventId);

    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public Booking? GetById(Guid id) => _bookings.FirstOrDefault(b => b.Id == id);

    /// <summary>
    /// Добавить бронь
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    public Booking Add(Booking booking)
    {
        _bookings.Add(booking);
        return booking;
    }
    /// <summary>
    /// Удалить бронь
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public bool Delete(Guid id)
    {
        var booking = GetById(id);
        if (booking == null) return false;

        return _bookings.Remove(booking);
    }
}