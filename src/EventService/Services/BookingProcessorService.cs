using Microsoft.Extensions.Options;

namespace Sprint1;

/// <summary>
/// Фоновый сервис по обработке броней
/// </summary>
public class BookingProcessorService(
    IServiceScopeFactory scopeFactory,
    IOptions<BookingProcessorOptions> options,
    ILogger<BookingProcessorService> logger) : BackgroundService
{
    private readonly BookingProcessorOptions _options = options.Value;

    /// <summary>
    /// Основной метод работы сервиса
    /// </summary>
    /// <param name="stoppingToken"></param>
    /// <returns></returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollingInterval = TimeSpan.FromSeconds(_options.PollingIntervalSeconds);
        
        logger.LogInformation("Фоновый сервис обработки бронирований запущен.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingBookingsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Нормальное завершение при остановке приложения
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка при обработке бронирований");
            }
            await Task.Delay(pollingInterval, stoppingToken); // Пауза между проверками - 5 секунд
        }

        logger.LogInformation("Фоновый сервис обработки бронирований остановлен.");
    }

    private async Task ProcessPendingBookingsAsync(CancellationToken stoppingToken)
    {
        var processingDelay = TimeSpan.FromSeconds(_options.ProcessingDelaySeconds);
        await using var scope = scopeFactory.CreateAsyncScope();
        var bookingRepository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();

        var allBookings = await bookingRepository.GetAllAsync();
        var pendingBookings = allBookings
            .Where(b => b.Status == BookingStatus.Pending)
            .ToList();

        foreach (var booking in pendingBookings)
        {
            if (stoppingToken.IsCancellationRequested)
                break;

            logger.LogInformation("Начата обработка брони ID {BookingId}...", booking.Id);

            await Task.Delay(processingDelay, stoppingToken); // Имитация вызова внешней системы

            booking.Status = BookingStatus.Confirmed;
            booking.ProcessedAt = DateTime.UtcNow;

            await bookingRepository.UpdateAsync(booking);
            logger.LogInformation("Бронь {BookingId} обработана и подтверждена", booking.Id);
        }
    }
}
