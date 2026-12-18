namespace Sprint1;

/// <summary>
/// DTO для получения события
/// </summary>
public class EventInfo
{
    /// <summary>
    /// ID события
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Название события
    /// </summary>
    public string Title { get; set; } = null!;

    /// <summary>
    /// Описание события (не обязательно)
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Дата начала события
    /// </summary>
    public DateTime? StartAt { get; set; }

    /// <summary>
    /// Дата окончания события
    /// </summary>
    public DateTime? EndAt { get; set; }

    /// <summary>
    /// Общее количество мест на событии
    /// </summary>
    public int TotalSeats { get; set; }

    /// <summary>
    /// Текущее количество свободных мест
    /// </summary>
    public int AvailableSeats { get; set; }
}
