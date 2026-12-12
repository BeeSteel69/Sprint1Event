using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace Sprint1;

/// <summary>
/// Класс Unit тестов для BookingService
/// </summary>
public class BookingServiceTests
{
    /// <summary>
    /// Создание брони для существующего события
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task CreateBookingAsync_ExistingEvent_ReturnsPendingBooking()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();
        mockEventService.Setup(es => es.EventExistsAsync(eventId))
            .ReturnsAsync(true); // Событие существует
        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        // Act
        var result = await service.CreateBookingAsync(eventId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(eventId, result.EventId);
        Assert.Equal(BookingStatus.Pending, result.Status);
        Assert.Null(result.ProcessedAt);

        mockRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Once);
    }

    /// <summary>
    /// Создание нескольких броней для одного события
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task CreateMultipleBookingsForSameEvent_ReturnsUniqueIds()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();
        mockEventService.Setup(es => es.EventExistsAsync(eventId))
            .ReturnsAsync(true); // Событие существует
        var service = new BookingService(mockRepo.Object, mockEventService.Object);
        var bookingIds = new List<Guid>();

        // Act
        const int bookingCount = 5;
        for (int i = 0; i < bookingCount; i++)
        {
            var booking = await service.CreateBookingAsync(eventId);
            bookingIds.Add(booking.Id);
        }

        // Assert
        Assert.Equal(bookingCount, bookingIds.Count);
        Assert.True(bookingIds.Distinct().Count() == bookingCount, "Все ID должны быть уникальными");
        Assert.True(bookingIds.All(id => id != Guid.Empty), "ID не должны быть пустыми");

        foreach (var bookingId in bookingIds)
        {
            Assert.NotEqual(bookingId, Guid.Empty);
        }

        mockRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Exactly(bookingCount));
    }

    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task GetBookingByIdAsync_ValidId_ReturnsCorrectBookingInfo()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();
        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        var testBooking = new Booking(bookingId, eventId);

        mockRepo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(testBooking);

        // Act
        var result = await service.GetBookingByIdAsync(bookingId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(bookingId, result.Id);
        Assert.Equal(eventId, result.EventId);
        Assert.Equal(BookingStatus.Pending, result.Status);
        Assert.Equal(testBooking.CreatedAt, result.CreatedAt);
        Assert.Null(result.ProcessedAt);
    }

    /// <summary>
    /// Получить бронь - отражает изменение статуса 
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task GetBookingByIdAsync_AfterProcessorRuns_ReturnsUpdatedStatus()
    {
        // Arrange
        var storage = new InMemoryStorage();
        var bookingRepository = new InMemoryBookingRepository(storage);
        var eventId = Guid.NewGuid();
        var bookingId = Guid.NewGuid();
        var booking = new Booking(bookingId, eventId);

        await bookingRepository.AddAsync(booking);

        var services = new ServiceCollection();
        services.AddSingleton(storage);
        services.AddScoped<IBookingRepository, InMemoryBookingRepository>();
        using var serviceProvider = services.BuildServiceProvider();

        var options = Options.Create(new BookingProcessorOptions
        {
            PollingIntervalSeconds = 1,
            ProcessingDelaySeconds = 0,
            MaxDegreeOfParallelism = 1
        });

        var processor = new BookingProcessorService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            options,
            NullLogger<BookingProcessorService>.Instance);

        var bookingService = new BookingService(bookingRepository, Mock.Of<IEventService>());

        // Act
        using var cts = new CancellationTokenSource();
        await processor.StartAsync(cts.Token);

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while ((await bookingRepository.GetByIdAsync(booking.Id))?.Status == BookingStatus.Pending
               && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20);
        }

        await cts.CancelAsync();
        await processor.StopAsync(CancellationToken.None);

        var result = await bookingService.GetBookingByIdAsync(booking.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(BookingStatus.Confirmed, result.Status);
        Assert.NotNull(result.ProcessedAt);
    }

    /// <summary>
    /// Создание брони для несуществующего события
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task CreateBookingAsync_NonexistentEvent_Returns404()
    {
        // Arrange
        var nonexistentEventId = Guid.NewGuid();
        var mockRepo = new Mock<IBookingRepository>();
        var mockEventService = new Mock<IEventService>();

        mockEventService.Setup(es => es.EventExistsAsync(nonexistentEventId))
            .ReturnsAsync(false); // Событие не найдено

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        // Act
        Func<Task> act = () => service.CreateBookingAsync(nonexistentEventId);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
    }
    /// <summary>
    /// Создание брони для удалённого события
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task CreateBookingAsync_DeletedEvent_Returns404()
    {
        // Arrange
        var deletedEventId = Guid.NewGuid();
        var mockRepo = new Mock<IBookingRepository>();
        var mockEventService = new Mock<IEventService>();

        mockEventService.Setup(es => es.EventExistsAsync(deletedEventId))
            .ReturnsAsync(false); // Событие не существует или удалено

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateBookingAsync(deletedEventId));
    }
    /// <summary>
    /// Получение брони по несуществующему id
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task GetBookingByIdAsync_NonexistentId_Returns404()
    {
        // Arrange
        var nonexistentBookingId = Guid.NewGuid();
        var mockRepo = new Mock<IBookingRepository>();
        var mockEventService = new Mock<IEventService>();

        mockRepo.Setup(r => r.GetByIdAsync(nonexistentBookingId))
            .ReturnsAsync((Booking?)null); // Имитируем отсутствие брони

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.GetBookingByIdAsync(nonexistentBookingId));
    }
}