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
        IEnumerable<Booking> pendingBookings;

        await using (var readScope = scopeFactory.CreateAsyncScope())
        {
            var bookingRepository = readScope.ServiceProvider.GetRequiredService<IBookingRepository>();
            pendingBookings = (await bookingRepository.GetAllAsync())
                .Where(b => b.Status == BookingStatus.Pending).OrderBy(b => b.CreatedAt).ToList();
        }

        var processingDelay = TimeSpan.FromSeconds(_options.ProcessingDelaySeconds);
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism,
            CancellationToken = stoppingToken
        };

        await Parallel.ForEachAsync(pendingBookings, parallelOptions, async (booking, ct) =>
        {
            logger.LogInformation("Начата обработка брони ID {BookingId}...", booking.Id);
            // Имитация внешнего вызова
            await Task.Delay(processingDelay, ct);

            var updatedBooking = new Booking(booking.Id, booking.EventId)
            {
                Status = BookingStatus.Confirmed,
                CreatedAt = booking.CreatedAt,
                ProcessedAt = DateTime.UtcNow
            };

            await using var writeScope = scopeFactory.CreateAsyncScope();
            var bookingRepository = writeScope.ServiceProvider.GetRequiredService<IBookingRepository>();

            await bookingRepository.UpdateAsync(updatedBooking);
            logger.LogInformation("Бронь {BookingId} обработана и подтверждена", booking.Id);
        });
    }
}
