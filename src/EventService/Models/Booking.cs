namespace Sprint1;

/// <summary>
/// Класс Booking (бронирование)
/// </summary>
public class Booking
{
    /// <summary>
    /// Уникальный идентификатор брони
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Идентификатор события
    /// </summary>
    public Guid EventId { get; set; }
    /// <summary>
    /// Статус брони
    /// </summary>
    public BookingStatus Status { get; set; }
    /// <summary>
    /// Дата и время создания
    /// </summary>
    public DateTime CreatedAt { get; set; }
    /// <summary>
    /// Опциональная дата обработки
    /// </summary>
    public DateTime? ProcessedAt { get; set; }
    /// <summary>
    /// Конструктор 1
    /// </summary>
    /// <param name="eventId"></param>
    public Booking(Guid eventId)
    {
        Id = Guid.NewGuid();
        EventId = eventId;
        Status = BookingStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        ProcessedAt = null;
    }
    /// <summary>
    /// Конструктор 2
    /// </summary>
    /// <param name="bookingId"></param>
    /// <param name="eventId"></param>
    public Booking(Guid bookingId, Guid eventId)
    {
        Id = bookingId;
        EventId = eventId;
        Status = BookingStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        ProcessedAt = null;
    }
    /// <summary>
    /// Подтверждает бронирование
    /// </summary>
    public void Confirm()
    {
        Status = BookingStatus.Confirmed;
        ProcessedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Отклоняет бронирование
    /// </summary>
    public void Reject()
    {
        Status = BookingStatus.Rejected;
        ProcessedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Статус бронирования (структура)
/// </summary>
public enum BookingStatus
{
    /// <summary>
    /// Бронь создана, ожидает обработки
    /// </summary>
    Pending = 0,
    /// <summary>
    /// Бронь подтверждена
    /// </summary>
    Confirmed = 1,
    /// <summary>
    /// Бронь отклонена
    /// </summary>
    Rejected = 2
}