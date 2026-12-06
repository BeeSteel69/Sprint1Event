namespace Sprint1;

/// <summary>
/// Репозиторий броней
/// </summary>
public class InMemoryBookingRepository(InMemoryStorage storage) : IBookingRepository
{
    /// <summary>
    /// Получиить все брони
    /// </summary>
    /// <returns></returns>
    public async Task<IEnumerable<Booking>> GetAllAsync()
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            return storage.Bookings.ToList();
        }
    }
    /// <summary>
    /// Получить бронь по id события 
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public async Task<IEnumerable<Booking>> GetByEventIdAsync(Guid eventId)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            return storage.Bookings.Where(b => b.EventId == eventId).ToList();
        }
    }
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<Booking?> GetByIdAsync(Guid id)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            return storage.Bookings.FirstOrDefault(b => b.Id == id);
        }
    }

    /// <summary>
    /// Добавить бронь
    /// </summary>
    /// <param name="booking"></param>
    /// <returns></returns>
    public async Task<Booking> AddAsync(Booking booking)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            storage.Bookings.Add(booking);
        }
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
        lock (storage.SyncRoot)
        {
            var index = storage.Bookings.FindIndex(b => b.Id == booking.Id);
            if (index == -1) return false;

            storage.Bookings[index] = booking;
            return true;
        }
    }
    /// <summary>
    /// Удалить бронь
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<bool> DeleteAsync(Guid id)
    {
        await Task.Delay(1);
        lock (storage.SyncRoot)
        {
            var booking = storage.Bookings.FirstOrDefault(b => b.Id == id);
            if (booking == null) return false;

            return storage.Bookings.Remove(booking);
        }
    }
}