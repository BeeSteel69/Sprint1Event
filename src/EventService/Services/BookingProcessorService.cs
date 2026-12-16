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
    /// Основной метод работы фонового сервиса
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
                await Task.Delay(pollingInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка при обработке бронирований");
                await Task.Delay(pollingInterval, stoppingToken);
            }
        }

        logger.LogInformation("Фоновый сервис обработки бронирований остановлен.");
    }

    private async Task ProcessPendingBookingsAsync(CancellationToken stoppingToken)
    {
        List<Booking> pendingBookings;

        await using (var readScope = scopeFactory.CreateAsyncScope())
        {
            var bookingRepository = readScope.ServiceProvider.GetRequiredService<IBookingRepository>();
            pendingBookings = (await bookingRepository.GetAllAsync())
                .Where(b => b.Status == BookingStatus.Pending)
                .OrderBy(b => b.CreatedAt)
                .ToList();
        }

        if (pendingBookings.Count == 0)
        {
            return;
        }

        var tasks = pendingBookings.Select(booking => ProcessBookingAsync(booking, stoppingToken));
        await Task.WhenAll(tasks);
    }

    private async Task ProcessBookingAsync(Booking booking, CancellationToken stoppingToken)
    {
        var processingDelay = TimeSpan.FromSeconds(_options.ProcessingDelaySeconds);
        var startedAt = DateTimeOffset.UtcNow;

        try
        {
            logger.LogInformation(
                "Начата обработка брони ID {BookingId} в {StartedAt:O}...",
                booking.Id,
                startedAt);

            // Имитация внешнего вызова
            await Task.Delay(processingDelay, stoppingToken);

            await using var writeScope = scopeFactory.CreateAsyncScope();
            var bookingRepository = writeScope.ServiceProvider.GetRequiredService<IBookingRepository>();
            var eventRepository = writeScope.ServiceProvider.GetRequiredService<IEventRepository>();

            var eventItem = await eventRepository.GetByIdAsync(booking.EventId);
            if (eventItem is null)
            {
                booking.Reject();
                await bookingRepository.UpdateAsync(booking);

                var rejectedAt = DateTimeOffset.UtcNow;
                logger.LogWarning(
                    "Бронь {BookingId} отклонена: событие {EventId} не найдено. Старт: {StartedAt:O}, окончание: {FinishedAt:O} ({DurationMs} мс).",
                    booking.Id,
                    booking.EventId,
                    startedAt,
                    rejectedAt,
                    (rejectedAt - startedAt).TotalMilliseconds);
                return;
            }

            booking.Confirm();
            await bookingRepository.UpdateAsync(booking);

            var finishedAt = DateTimeOffset.UtcNow;
            logger.LogInformation(
                "Бронь {BookingId} обработана и подтверждена. Старт: {StartedAt:O}, окончание: {FinishedAt:O} ({DurationMs} мс).",
                booking.Id,
                startedAt,
                finishedAt,
                (finishedAt - startedAt).TotalMilliseconds);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // При остановке приложения просто прерываем выполнение без отклонения брони
            throw;
        }
        catch (Exception ex)
        {
            var failedAt = DateTimeOffset.UtcNow;
            logger.LogError(
                ex,
                "Непредвиденная ошибка при обработке брони {BookingId} (старт: {StartedAt:O}, сбой: {FinishedAt:O}, длительность: {DurationMs} мс). Отклоняем бронь и возвращаем место.",
                booking.Id,
                startedAt,
                failedAt,
                (failedAt - startedAt).TotalMilliseconds);

            try
            {
                await using var rollbackScope = scopeFactory.CreateAsyncScope();
                var bookingRepository = rollbackScope.ServiceProvider.GetRequiredService<IBookingRepository>();
                var eventRepository = rollbackScope.ServiceProvider.GetRequiredService<IEventRepository>();

                booking.Reject();
                await bookingRepository.UpdateAsync(booking);

                var eventItem = await eventRepository.GetByIdAsync(booking.EventId);
                if (eventItem is not null)
                {
                    eventItem.ReleaseSeats();
                    await eventRepository.UpdateAsync(eventItem);
                }
            }
            catch (Exception rollbackEx)
            {
                logger.LogError(rollbackEx, "Критическая ошибка при откате брони {BookingId}.", booking.Id);
            }
        }
    }
}
