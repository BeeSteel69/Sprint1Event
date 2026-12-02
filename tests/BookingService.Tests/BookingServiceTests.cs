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
    public async Task GetBookingByIdAsync_AfterStatusChange_ReturnsUpdatedStatus()
    {
        // Arrange
        var bookingId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var mockEventService = new Mock<IEventService>();
        var mockRepo = new Mock<IBookingRepository>();
        var service = new BookingService(mockRepo.Object, mockEventService.Object);

        var initialBooking = new Booking (bookingId, eventId);

        mockRepo.Setup(r => r.GetByIdAsync(bookingId)).ReturnsAsync(initialBooking);

        // Act: меняем статус
        initialBooking.Status = BookingStatus.Confirmed;
        mockRepo.Setup(r => r.UpdateAsync(initialBooking));

        var updatedBooking = await service.GetBookingByIdAsync(bookingId);

        // Assert: статус должен быть актуальным
        Assert.Equal(BookingStatus.Confirmed, updatedBooking.Status);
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

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateBookingAsync(nonexistentEventId));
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