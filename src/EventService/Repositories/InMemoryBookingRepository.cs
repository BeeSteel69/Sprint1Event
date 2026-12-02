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
    public async Task<IEnumerable<Booking>> GetAllAsync() 
    {
        await Task.Delay(1); 
        return _bookings;
    } 
    /// <summary>
    /// Получить бронь по id события 
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public async Task<IEnumerable<Booking>> GetByEventIdAsync(Guid eventId)
    {
        await Task.Delay(1);
        return _bookings.Where(b => b.EventId == eventId);
    }
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<Booking?> GetByIdAsync(Guid id)
    {
        await Task.Delay(1);
        return _bookings.FirstOrDefault(b => b.Id == id);
    }

    /// <summary>
    /// Добавить бронь
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    public async Task<Booking> AddAsync(Booking booking)
    {
        await Task.Delay(1);
        _bookings.Add(booking);
        return booking;
    }
    /// <summary>
    /// Обновить бронь
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    public async Task<bool> UpdateAsync(Booking booking)
    {
        await Task.Delay(1);
        var index = _bookings.FindIndex(b => b.Id == booking.Id);
        if (index == -1) return false;

        _bookings[index] = booking;

        return true;
    }
    /// <summary>
    /// Удалить бронь
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<bool> DeleteAsync(Guid id)
    {
        var booking = await GetByIdAsync(id);
        if (booking == null) return false;

        return _bookings.Remove(booking);
    }
}