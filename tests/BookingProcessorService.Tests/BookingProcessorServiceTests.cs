using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Sprint1;

public class BookingProcessorServiceTests
{
    private static IServiceScopeFactory CreateScopeFactory(IBookingRepository repository)
    {
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider
            .Setup(sp => sp.GetService(typeof(IBookingRepository)))
            .Returns(repository);

        var scope = new Mock<IServiceScope>();
        scope.Setup(s => s.ServiceProvider).Returns(serviceProvider.Object);

        var scopeFactory = new Mock<IServiceScopeFactory>();

        // CreateAsyncScope() — статический метод расширения, который Moq не перехватывает;
        // для IServiceScopeFactory без реализации IAsyncServiceScopeFactory он делегирует вызов в CreateScope().
        scopeFactory.Setup(f => f.CreateScope()).Returns(scope.Object);

        return scopeFactory.Object;
    }

    private static IOptions<BookingProcessorOptions> CreateOptions(
        int pollingIntervalSeconds = 1,
        int processingDelaySeconds = 0,
        int maxDegreeOfParallelism = 4)
    {
        return Options.Create(new BookingProcessorOptions
        {
            PollingIntervalSeconds = pollingIntervalSeconds,
            ProcessingDelaySeconds = processingDelaySeconds,
            MaxDegreeOfParallelism = maxDegreeOfParallelism
        });
    }

    [Fact]
    public async Task ExecuteAsync_PendingBookingsExist_ConfirmsAndUpdatesAllPendingBookings()
    {
        // Arrange
        var pending1 = new Booking(Guid.NewGuid(), Guid.NewGuid());
        var pending2 = new Booking(Guid.NewGuid(), Guid.NewGuid());
        var alreadyConfirmed = new Booking(Guid.NewGuid(), Guid.NewGuid())
        {
            Status = BookingStatus.Confirmed,
            ProcessedAt = DateTime.UtcNow.AddMinutes(-10)
        };

        var updatedCount = 0;
        var bothProcessed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var mockRepo = new Mock<IBookingRepository>();

        mockRepo
            .Setup(r => r.GetAllAsync())
            .ReturnsAsync([pending1, pending2, alreadyConfirmed]);

        mockRepo
            .Setup(r => r.UpdateAsync(It.IsAny<Booking>()))
            .Callback(() =>
            {
                if (Interlocked.Increment(ref updatedCount) >= 2)
                {
                    bothProcessed.TrySetResult();
                }
            })
            .ReturnsAsync(true);

        var sut = new BookingProcessorService(
            CreateScopeFactory(mockRepo.Object),
            CreateOptions(pollingIntervalSeconds: 1, processingDelaySeconds: 0, maxDegreeOfParallelism: 1),
            NullLogger<BookingProcessorService>.Instance);

        using var cts = new CancellationTokenSource();

        // Act
        await sut.StartAsync(cts.Token);

        await bothProcessed.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await cts.CancelAsync();
        await sut.StopAsync(CancellationToken.None);

        // Assert
        Assert.Equal(BookingStatus.Pending, pending1.Status);
        Assert.Equal(BookingStatus.Pending, pending2.Status);

        mockRepo.Verify(
            r => r.UpdateAsync(It.Is<Booking>(b =>
                b.Id == pending1.Id &&
                b.Status == BookingStatus.Confirmed &&
                b.ProcessedAt != null)),
            Times.Once);

        mockRepo.Verify(
            r => r.UpdateAsync(It.Is<Booking>(b =>
                b.Id == pending2.Id &&
                b.Status == BookingStatus.Confirmed &&
                b.ProcessedAt != null)),
            Times.Once);

        mockRepo.Verify(
            r => r.UpdateAsync(It.Is<Booking>(b => b.Id == alreadyConfirmed.Id)),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_NoPendingBookings_DoesNotCallUpdate()
    {
        // Arrange
        var confirmed = new Booking(Guid.NewGuid(), Guid.NewGuid());
        confirmed.Status = BookingStatus.Confirmed;

        var getAllCalled = false;
        var mockRepo = new Mock<IBookingRepository>();
        mockRepo
            .Setup(r => r.GetAllAsync())
            .Callback(() => getAllCalled = true)
            .ReturnsAsync([confirmed]);

        var sut = new BookingProcessorService(
            CreateScopeFactory(mockRepo.Object),
            CreateOptions(),
            NullLogger<BookingProcessorService>.Instance);

        using var cts = new CancellationTokenSource();

        // Act
        await sut.StartAsync(cts.Token);

        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (!getAllCalled && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        await cts.CancelAsync();
        await sut.StopAsync(CancellationToken.None);

        // Assert
        mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRepositoryThrowsException_LogsErrorAndContinuesRunning()
    {
        // Arrange
        var pending = new Booking(Guid.NewGuid(), Guid.NewGuid());
        var processedSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var callCount = 0;
        var mockRepo = new Mock<IBookingRepository>();
        mockRepo
            .Setup(r => r.GetAllAsync())
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                {
                    throw new InvalidOperationException("Временный сбой БД");
                }
                return [pending];
            });

        mockRepo
            .Setup(r => r.UpdateAsync(It.IsAny<Booking>()))
            .Callback(() => processedSignal.TrySetResult())
            .ReturnsAsync(true);

        var mockLogger = new Mock<ILogger<BookingProcessorService>>();

        var sut = new BookingProcessorService(
            CreateScopeFactory(mockRepo.Object),
            CreateOptions(pollingIntervalSeconds: 1, processingDelaySeconds: 0),
            mockLogger.Object);

        using var cts = new CancellationTokenSource();

        // Act
        await sut.StartAsync(cts.Token);

        // Ждём первый ошибочный проход и второй успешный проход с запасом для CI
        await processedSignal.Task.WaitAsync(TimeSpan.FromSeconds(10));

        await cts.CancelAsync();
        await sut.StopAsync(CancellationToken.None);

        // Assert
        Assert.Equal(BookingStatus.Pending, pending.Status);
        mockRepo.Verify(
            r => r.UpdateAsync(It.Is<Booking>(b =>
                b.Id == pending.Id &&
                b.Status == BookingStatus.Confirmed &&
                b.ProcessedAt != null)),
            Times.Once);
        mockLogger.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}