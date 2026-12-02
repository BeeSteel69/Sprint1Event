namespace Sprint1;

/// <summary>
/// Класс Event(событие)
/// </summary>
public class Event
{
    /// <summary>
    /// ID события
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Название события
    /// </summary>
    public string Title { get; set; } = null!;

    /// <summary>
    /// Описние события (не обязательно)
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Дата начала события
    /// </summary>
    public DateTime StartAt { get; set; }

    /// <summary>
    /// Дата окончания события
    /// </summary>
    public DateTime EndAt { get; set; }

    /// <summary>
    /// Конструктор класса Event
    /// </summary>
    /// <param name="title"></param>
    /// <param name="startAt"></param>
    /// <param name="endAt"></param>
    /// <param name="description"></param>
    public Event(string title, DateTime startAt, DateTime endAt, string? description = "")
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        StartAt = startAt;
        EndAt = endAt;
    }
}