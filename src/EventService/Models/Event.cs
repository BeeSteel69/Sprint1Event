using System.ComponentModel.DataAnnotations;

namespace Sprint1;

/// <summary>
/// Класс Event(событие)
/// </summary>
public class Event
{
    private readonly object _seatLock = new();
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
    /// Общее количество мест на событие
    /// </summary>
    public int TotalSeats { get; private set; }
    /// <summary>
    /// Текущее количество свободных мест
    /// </summary>
    public int AvailableSeats { get; private set; }

    /// <summary>
    /// Пустой конструктор нужен для EF Core
    /// </summary>
    protected Event() { }
    /// <summary>
    /// Конструктор класса Event
    /// </summary>
    /// <param name="title"></param>
    /// <param name="startAt"></param>
    /// <param name="endAt"></param>
    /// <param name="description"></param>
    /// <param name="totalSeats"></param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    private Event(string title, DateTime startAt, DateTime endAt, int totalSeats, string? description = "")
    {
        Id = Guid.NewGuid();
        Title = title;
        StartAt = startAt;
        EndAt = endAt;
        TotalSeats = totalSeats;
        AvailableSeats = totalSeats;
        Description = description;
    }
    /// <summary>
    /// Создание события
    /// </summary>
    /// <param name="title"></param>
    /// <param name="startAt"></param>
    /// <param name="endAt"></param>
    /// <param name="totalSeats"></param>
    /// <param name="description"></param>
    /// <returns></returns>
    /// <exception cref="ValidationException"></exception>
    public static Event Create(string title, DateTime startAt, DateTime endAt, int totalSeats, string? description = null)
    {
        if (totalSeats <= 0)
        {
            throw new ValidationException("Общее количество мест (totalSeats) должно быть больше нуля.");
        }

        return new Event(title, startAt, endAt, totalSeats, description);
    }
    /// <summary>
    /// Обновление кол-во общего чила мест
    /// </summary>
    /// <param name="newTotalSeats"></param>
    /// <exception cref="ValidationException"></exception>
    public void UpdateTotalSeats(int newTotalSeats)
    {
        if (newTotalSeats <= 0)
        {
            throw new ValidationException("Общее количество мест (TotalSeats) обязательно и должно быть >= 1.");
        }

        lock (_seatLock)
        {
            var bookedSeats = TotalSeats - AvailableSeats;
            if (newTotalSeats < bookedSeats)
            {
                throw new ValidationException($"Нельзя уменьшить количество мест до {newTotalSeats}, так как уже забронировано {bookedSeats}.");
            }

            TotalSeats = newTotalSeats;
            AvailableSeats = newTotalSeats - bookedSeats;
        }
    }

    /// <summary>
    /// Проверка наличия свободных мест
    /// </summary>
    /// <param name="count"></param>
    /// <returns></returns>
    /// <exception cref="ValidationException"></exception>
    public bool TryReserveSeats(int count = 1)
    {
        if (count <= 0)
            throw new ValidationException("Количество бронируемых мест должно быть больше нуля.");

        lock (_seatLock)
        {
            if (AvailableSeats < count)
                return false;

            AvailableSeats -= count;
            return true;
        }
    }

    /// <summary>
    /// Освобождение мест
    /// </summary>
    /// <param name="count"></param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public void ReleaseSeats(int count = 1)
    {
        if (count <= 0)
            throw new InvalidOperationException("Количество мест должно быть больше нуля.");

        lock (_seatLock)
        {
            if (AvailableSeats + count > TotalSeats)
                throw new InvalidOperationException("Невозможно освободить больше мест, чем предусмотрено вместимостью события.");

            AvailableSeats += count;
        }
    }
}