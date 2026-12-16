using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using System.Collections.Concurrent;

namespace Sprint1;

/// <summary>
/// Класс Unit тестов для BookingService
/// </summary>
public class BookingServiceTests
{
    /// <summary>
    /// Вспомогательный метод
    /// </summary>
    /// <param name="totalSeats"></param>
    /// <returns></returns>
    private static Event CreateTestEvent(int totalSeats = 10)
    {
        return Event.Create(
            "Test Event",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(2),
            totalSeats: totalSeats);
    }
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
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();

        const int bookingCount = 5;
        var existingEvent = Event.Create(
            "Test Event",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(2),
            totalSeats: bookingCount);

        mockEventService.Setup(es => es.GetEventByIdAsync(existingEvent.Id))
            .ReturnsAsync(existingEvent);

        var service = new BookingService(mockRepo.Object, mockEventService.Object);
        var bookings = new List<Booking>();

        // Act
        for (int i = 0; i < bookingCount; i++)
        {
            var booking = await service.CreateBookingAsync(existingEvent.Id);
            bookings.Add(booking);
        }

        // Assert
        var bookingIds = bookings.Select(b => b.Id).ToList();

        Assert.Equal(bookingCount, bookings.Count);
        Assert.Equal(bookingCount, bookingIds.Distinct().Count());

        Assert.All(bookings, b =>
        {
            Assert.NotEqual(Guid.Empty, b.Id);
            Assert.Equal(existingEvent.Id, b.EventId);
            Assert.Equal(BookingStatus.Pending, b.Status);
        });
        Assert.Equal(0, existingEvent.AvailableSeats);

        mockRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Exactly(bookingCount));
        mockEventService.Verify(es => es.UpdateEventAsync(existingEvent), Times.Exactly(bookingCount));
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
    /// Конкурентное бронирование в пределах вместимости возвращает уникальные Id для всех броней
    /// </summary>
    /// <returns></returns>
    [Fact]
    public async Task CreateBookingAsync_ConcurrentRequestsExceedingCapacity_PreventsOverbooking()
    {
        // Arrange
        const int totalSeats = 5;
        const int totalRequests = 20;

        var storage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(storage);
        var bookingRepository = new InMemoryBookingRepository(storage);
        var eventService = new EventService(eventRepository);

        var createdEventInfo = await eventService.CreateEventAsync(new EventDto
        {
            Title = "Concurrent Overbooking Event",
            StartAt = DateTime.UtcNow.AddDays(1),
            EndAt = DateTime.UtcNow.AddDays(2),
            TotalSeats = totalSeats
        });

        var bookingService = new BookingService(bookingRepository, eventService);
        var startBarrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var successfulBookings = new ConcurrentBag<Booking>();
        var rejectedExceptions = new ConcurrentBag<NoAvailableSeatsException>();
        var seatsAfterEachSuccess = new ConcurrentBag<int>();

        // Act
        var tasks = Enumerable.Range(0, totalRequests)
            .Select(_ => Task.Run(async () =>
            {
                await startBarrier.Task;

                try
                {
                    var booking = await bookingService.CreateBookingAsync(createdEventInfo.Id);
                    successfulBookings.Add(booking);

                    var eventSnapshot = await eventService.GetEventByIdAsync(createdEventInfo.Id);
                    seatsAfterEachSuccess.Add(eventSnapshot.AvailableSeats);
                }
                catch (NoAvailableSeatsException ex)
                {
                    rejectedExceptions.Add(ex);
                }
            }))
            .ToList();

        startBarrier.SetResult();
        await Task.WhenAll(tasks);

        // Assert
        var updatedEvent = await eventService.GetEventByIdAsync(createdEventInfo.Id);

        Assert.Equal(totalSeats, successfulBookings.Count);
        Assert.Equal(totalRequests - totalSeats, rejectedExceptions.Count);
        Assert.Equal(totalSeats, successfulBookings.Select(b => b.Id).Distinct().Count());
        Assert.All(successfulBookings, b =>
        {
            Assert.NotEqual(Guid.Empty, b.Id);
            Assert.Equal(BookingStatus.Pending, b.Status);
        });

        Assert.All(seatsAfterEachSuccess, seats => Assert.InRange(seats, 0, totalSeats - 1));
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
        var eventRepository = new InMemoryEventRepository(storage);

        // 1. Создаём и сохраняем событие, чтобы процессор не отклонил бронь
        var testEvent = Event.Create(
            "Test Event",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(2),
            totalSeats: 10);
        await eventRepository.AddAsync(testEvent);

        var booking = new Booking(Guid.NewGuid(), testEvent.Id);
        await bookingRepository.AddAsync(booking);

        var services = new ServiceCollection();
        services.AddSingleton(storage);
        services.AddScoped<IBookingRepository, InMemoryBookingRepository>();
        services.AddScoped<IEventRepository, InMemoryEventRepository>();
        using var serviceProvider = services.BuildServiceProvider();

        var options = Options.Create(new BookingProcessorOptions
        {
            PollingIntervalSeconds = 1,
            ProcessingDelaySeconds = 0,
            MaxDegreeOfParallelism = 1
        });

        // Передайте сюда актуальные параметры конструктора вашего BookingProcessorService
        var processor = new BookingProcessorService(
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            options,
            NullLogger<BookingProcessorService>.Instance);

        var bookingService = new BookingService(bookingRepository, Mock.Of<IEventService>());

        // Act
        using var cts = new CancellationTokenSource();
        await processor.StartAsync(cts.Token);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while ((await bookingRepository.GetByIdAsync(booking.Id))?.Status == BookingStatus.Pending
               && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
        }

        await processor.StopAsync(CancellationToken.None);

        var result = await bookingService.GetBookingByIdAsync(booking.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(BookingStatus.Confirmed, result.Status);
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

    /// <summary>
    /// После исчерпания всех мест следующая попытка бронирования выбрасывает NoAvailableSeatsException
    /// </summary>
    [Fact]
    public async Task CreateBookingAsync_AfterSeatsExhausted_ThrowsNoAvailableSeatsException()
    {
        // Arrange
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();
        var existingEvent = CreateTestEvent(totalSeats: 2);

        mockEventService.Setup(es => es.GetEventByIdAsync(existingEvent.Id))
            .ReturnsAsync(existingEvent);

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        await service.CreateBookingAsync(existingEvent.Id);
        await service.CreateBookingAsync(existingEvent.Id);

        // Act
        Func<Task> act = () => service.CreateBookingAsync(existingEvent.Id);

        // Assert
        await Assert.ThrowsAsync<NoAvailableSeatsException>(act);
        Assert.Equal(0, existingEvent.AvailableSeats);
        mockRepo.Verify(r => r.AddAsync(It.IsAny<Booking>()), Times.Exactly(2));
    }

    /// <summary>
    /// Переход брони в статус Confirmed заполняет Status и ProcessedAt
    /// </summary>
    [Fact]
    public void Booking_Confirm_SetsConfirmedStatusAndProcessedAt()
    {
        // Arrange
        var booking = new Booking(Guid.NewGuid());

        // Act
        booking.Confirm();

        // Assert
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.NotNull(booking.ProcessedAt);
    }

    /// <summary>
    /// Переход брони в статус Rejected заполняет Status и ProcessedAt
    /// </summary>
    [Fact]
    public void Booking_Reject_SetsRejectedStatusAndProcessedAt()
    {
        // Arrange
        var booking = new Booking(Guid.NewGuid());

        // Act
        booking.Reject();

        // Assert
        Assert.Equal(BookingStatus.Rejected, booking.Status);
        Assert.NotNull(booking.ProcessedAt);
    }

    /// <summary>
    /// После Reject() и ReleaseSeats() количество свободных мест восстанавливается
    /// </summary>
    [Fact]
    public async Task RejectAndReleaseSeats_RestoresAvailableSeats()
    {
        // Arrange
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();
        var existingEvent = CreateTestEvent(totalSeats: 3);

        mockEventService.Setup(es => es.GetEventByIdAsync(existingEvent.Id))
            .ReturnsAsync(existingEvent);

        var service = new BookingService(mockRepo.Object, mockEventService.Object);
        var booking = await service.CreateBookingAsync(existingEvent.Id);
        Assert.Equal(2, existingEvent.AvailableSeats);

        // Act
        booking.Reject();
        existingEvent.ReleaseSeats();

        // Assert
        Assert.Equal(BookingStatus.Rejected, booking.Status);
        Assert.Equal(3, existingEvent.AvailableSeats);
    }

    /// <summary>
    /// После Reject() и ReleaseSeats() можно успешно создать новую бронь на освободившееся место
    /// </summary>
    [Fact]
    public async Task RejectAndReleaseSeats_AllowsCreatingNewBookingForReleasedSeat()
    {
        // Arrange
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();
        var existingEvent = CreateTestEvent(totalSeats: 1);

        mockEventService.Setup(es => es.GetEventByIdAsync(existingEvent.Id))
            .ReturnsAsync(existingEvent);

        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        var firstBooking = await service.CreateBookingAsync(existingEvent.Id);
        Assert.Equal(0, existingEvent.AvailableSeats);

        firstBooking.Reject();
        existingEvent.ReleaseSeats();

        // Act
        var secondBooking = await service.CreateBookingAsync(existingEvent.Id);

        // Assert
        Assert.NotNull(secondBooking);
        Assert.NotEqual(firstBooking.Id, secondBooking.Id);
        Assert.Equal(BookingStatus.Pending, secondBooking.Status);
        Assert.Equal(0, existingEvent.AvailableSeats);
    }
}