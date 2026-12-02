using static Sprint1.Booking;

namespace Sprint1;

/// <summary>
/// Фоновый сервис по обработке броней
/// </summary>
public class BookingProcessorService : BackgroundService
{
    private readonly IBookingRepository _repository;
    private readonly ILogger<BookingProcessorService> _logger;

    private readonly TimeSpan _pollingInterval = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Конструктор
    /// </summary>
    /// <param name="repository"></param>
    /// <param name="logger"></param>
    public BookingProcessorService(IBookingRepository repository, ILogger<BookingProcessorService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Основной метод работы сервиса
    /// </summary>
    /// <param name="stoppingToken"></param>
    /// <returns></returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Фоновый сервис обработки бронирований запущен.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingBookingsAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Нормальное завершение при остановке приложения
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке бронирований");
            }
            await Task.Delay(_pollingInterval, stoppingToken); // Пауза между проверками - 5 секунд
        }

        _logger.LogInformation("Фоновый сервис обработки бронирований остановлен.");
    }

    private async Task ProcessPendingBookingsAsync(CancellationToken stoppingToken)
    {
        var pendingBookings = (await _repository.GetAllAsync())
           .Where(b => b.Status == BookingStatus.Pending)
           .ToList();

        foreach (var booking in pendingBookings)
        {
            if (stoppingToken.IsCancellationRequested)
                break;

            _logger.LogInformation("Начата обработка брони ID {BookingId}...", booking.Id);

            await Task.Delay(2000, stoppingToken); // Имитация вызова внешней системы

            booking.Status = BookingStatus.Confirmed;
            booking.ProcessedAt = DateTime.UtcNow;

            await _repository.UpdateAsync(booking);
            _logger.LogInformation("Бронь {BookingId} обработана и подтверждена", booking.Id);
        }
    }
}
