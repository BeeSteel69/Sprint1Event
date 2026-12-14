namespace Sprint1;

/// <summary>
/// Единое хранилище в памяти (события и брони)
/// </summary>
public class InMemoryStorage
{
    /// <summary>
    /// События
    /// </summary>
    public List<Event> Events { get; } = [];
    /// <summary>
    /// Брони
    /// </summary>
    public List<Booking> Bookings { get; } = [];
    /// <summary>
    /// Защита списков от одновременного обращения из HTTP-запросов
    /// </summary>
    public Lock SyncRoot { get; } = new();
}