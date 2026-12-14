namespace Sprint1;

/// <summary>
/// NoAvailableSeatsException 
/// </summary>
public class NoAvailableSeatsException : Exception
{
    /// <summary>
    /// Конструктор с готовым сообщением
    /// </summary>
    public NoAvailableSeatsException()
        : base("No available seats for this event")
    {
    }
    /// <summary>
    /// Конструктор с сообщением на входе
    /// </summary>
    /// <param name="message"></param>
    public NoAvailableSeatsException(string message)
        : base(message)
    {
    }
}