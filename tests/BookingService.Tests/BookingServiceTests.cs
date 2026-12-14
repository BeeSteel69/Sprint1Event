using Microsoft.Extensions.DependencyInjection;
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
    [Fact]
    public async Task CreateBookingAsync_ExistingEvent_ReturnsPendingBooking()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();

        var existingEvent = Event.Create(
            "Test Event",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(2),
            totalSeats: 10);

        mockEventService.Setup(es => es.GetEventByIdAsync(eventId))
            .ReturnsAsync(existingEvent);

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        // Act
        var result = await service.CreateBookingAsync(eventId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(eventId, result.EventId);
        Assert.Equal(BookingStatus.Pending, result.Status);
        Assert.Null(result.ProcessedAt);
        Assert.Equal(9, existingEvent.AvailableSeats);

        mockRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Once);
        mockEventService.Verify(es => es.UpdateEventAsync(existingEvent), Times.Once);
    }

    /// <summary>
    /// Создание нескольких броней для одного события
    /// </summary>
    [Fact]
    public async Task CreateMultipleBookingsForSameEvent_ReturnsUniqueIds()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();

        const int bookingCount = 5;
        var existingEvent = Event.Create(
            "Test Event",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(2),
            totalSeats: bookingCount);

        mockEventService.Setup(es => es.GetEventByIdAsync(eventId))
            .ReturnsAsync(existingEvent);

        var service = new BookingService(mockRepo.Object, mockEventService.Object);
        var bookingIds = new List<Guid>();

        // Act
        for (int i = 0; i < bookingCount; i++)
        {
            var booking = await service.CreateBookingAsync(eventId);
            bookingIds.Add(booking.Id);
        }

        // Assert
        Assert.Equal(bookingCount, bookingIds.Count);
        Assert.True(bookingIds.Distinct().Count() == bookingCount, "Все ID должны быть уникальными");
        Assert.True(bookingIds.All(id => id != Guid.Empty), "ID не должны быть пустыми");
        Assert.Equal(0, existingEvent.AvailableSeats);

        mockRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Exactly(bookingCount));
    }

    /// <summary>
    /// Ошибка при попытке забронировать место, когда свободных мест нет
    /// </summary>
    [Fact]
    public async Task CreateBookingAsync_NoAvailableSeats_ThrowsNoAvailableSeatsException()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();

        var existingEvent = Event.Create(
            "Full Event",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(2),
            totalSeats: 1);
        existingEvent.TryReserveSeats(); // Занимаем единственное место

        mockEventService.Setup(es => es.GetEventByIdAsync(eventId))
            .ReturnsAsync(existingEvent);

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        // Act
        Func<Task> act = () => service.CreateBookingAsync(eventId);

        // Assert
        var exception = await Assert.ThrowsAsync<NoAvailableSeatsException>(act);
        Assert.Equal("No available seats for this event", exception.Message);
        mockRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Never);
    }

    /// <summary>
    /// Конкурентное бронирование не допускает овербукинг
    /// </summary>
    [Fact]
    public async Task CreateBookingAsync_ConcurrentRequests_DoesNotExceedTotalSeats()
    {
        // Arrange
        const int totalSeats = 5;
        const int concurrentRequests = 20;

        var storage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(storage);
        var bookingRepository = new InMemoryBookingRepository(storage);
        var eventService = new EventService(eventRepository);

        var createdEventInfo = await eventService.CreateEventAsync(new EventDto
        {
            Title = "Concert",
            StartAt = DateTime.UtcNow.AddDays(1),
            EndAt = DateTime.UtcNow.AddDays(2),
            TotalSeats = totalSeats
        });

        var bookingService = new BookingService(bookingRepository, eventService);

        // Act
        var tasks = Enumerable.Range(0, concurrentRequests)
            .Select(_ => Task.Run(async () =>
            {
                try
                {
                    await bookingService.CreateBookingAsync(createdEventInfo.Id);
                    return true;
                }
                catch (NoAvailableSeatsException)
                {
                    return false;
                }
            }));

        var results = await Task.WhenAll(tasks);

        // Assert
        var successfulBookings = results.Count(r => r);
        var rejectedBookings = results.Count(r => !r);
        var updatedEvent = await eventService.GetEventByIdAsync(createdEventInfo.Id);

        Assert.Equal(totalSeats, successfulBookings);
        Assert.Equal(concurrentRequests - totalSeats, rejectedBookings);
        Assert.Equal(0, updatedEvent.AvailableSeats);
    }

    /// <summary>
    /// Получить бронь по id
    /// </summary>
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
    [Fact]
    public async Task CreateBookingAsync_NonexistentEvent_Returns404()
    {
        // Arrange
        var nonexistentEventId = Guid.NewGuid();
        var mockRepo = new Mock<IBookingRepository>();
        var mockEventService = new Mock<IEventService>();

        mockEventService.Setup(es => es.GetEventByIdAsync(nonexistentEventId))
            .ThrowsAsync(new InvalidOperationException("Невозможно получить несуществующее событие"));

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        // Act
        Func<Task> act = () => service.CreateBookingAsync(nonexistentEventId);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
    }

    /// <summary>
    /// Создание брони для удалённого события
    /// </summary>
    [Fact]
    public async Task CreateBookingAsync_DeletedEvent_Returns404()
    {
        // Arrange
        var deletedEventId = Guid.NewGuid();
        var mockRepo = new Mock<IBookingRepository>();
        var mockEventService = new Mock<IEventService>();

        mockEventService.Setup(es => es.GetEventByIdAsync(deletedEventId)).ThrowsAsync(new InvalidOperationException("Невозможно получить несуществующее событие"));
        var service = new BookingService(mockRepo.Object, mockEventService.Object);
        // Act
        Func<Task> act = () => service.CreateBookingAsync(deletedEventId);
        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
    }
    /// 
    /// Получение брони по несуществующему id
    /// 
    [Fact]
    public async Task GetBookingByIdAsync_NonexistentId_Returns404()
    {
        // Arrange
        var nonexistentBookingId = Guid.NewGuid();
        var mockRepo = new Mock<IBookingRepository>();
        var mockEventService = new Mock<IEventService>();
        mockRepo.Setup(r => r.GetByIdAsync(nonexistentBookingId))
        .ReturnsAsync((Booking?)null);
        var service = new BookingService(mockRepo.Object, mockEventService.Object);
        // Act
        Func<Task> act = () => service.GetBookingByIdAsync(nonexistentBookingId);
        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
    }
}