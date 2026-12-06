using Microsoft.Extensions.Logging.Abstractions;

namespace Sprint1;

public class InMemoryBookingRepositoryTests
{
    private static InMemoryBookingRepository CreateRepository(out InMemoryStorage storage)
    {
        storage = new InMemoryStorage();
        return new InMemoryBookingRepository(storage);
    }

    [Fact]
    public async Task AddAsync_ValidBooking_SavesToStorageAndReturnsBooking()
    {
        // Arrange
        var repository = CreateRepository(out var storage);
        var booking = new Booking(Guid.NewGuid());

        // Act
        var added = await repository.AddAsync(booking);

        // Assert
        Assert.Same(booking, added);
        Assert.Single(storage.Bookings);
        Assert.Equal(booking.Id, storage.Bookings[0].Id);
    }

    [Fact]
    public async Task GetAllAsync_WhenBookingsExist_ReturnsAllBookings()
    {
        // Arrange
        var repository = CreateRepository(out _);
        var booking1 = new Booking(Guid.NewGuid());
        var booking2 = new Booking(Guid.NewGuid());
        await repository.AddAsync(booking1);
        await repository.AddAsync(booking2);

        // Act
        var result = (await repository.GetAllAsync()).ToList();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, b => b.Id == booking1.Id);
        Assert.Contains(result, b => b.Id == booking2.Id);
    }

    [Fact]
    public async Task GetAllAsync_WhenEmpty_ReturnsEmptyCollection()
    {
        // Arrange
        var repository = CreateRepository(out _);

        // Act
        var result = await repository.GetAllAsync();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsBooking()
    {
        // Arrange
        var repository = CreateRepository(out _);
        var booking = new Booking(Guid.NewGuid());
        await repository.AddAsync(booking);

        // Act
        var found = await repository.GetByIdAsync(booking.Id);

        // Assert
        Assert.NotNull(found);
        Assert.Equal(booking.Id, found.Id);
        Assert.Equal(booking.EventId, found.EventId);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        // Arrange
        var repository = CreateRepository(out _);

        // Act
        var found = await repository.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(found);
    }

    [Fact]
    public async Task GetByEventIdAsync_ReturnsOnlyBookingsForTargetEvent()
    {
        // Arrange
        var repository = CreateRepository(out _);
        var targetEventId = Guid.NewGuid();
        var otherEventId = Guid.NewGuid();

        var booking1 = new Booking(targetEventId);
        var booking2 = new Booking(targetEventId);
        var otherBooking = new Booking(otherEventId);

        await repository.AddAsync(booking1);
        await repository.AddAsync(booking2);
        await repository.AddAsync(otherBooking);

        // Act
        var result = (await repository.GetByEventIdAsync(targetEventId)).ToList();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, b => Assert.Equal(targetEventId, b.EventId));
    }

    [Fact]
    public async Task UpdateAsync_ExistingBooking_UpdatesFieldsAndReturnsTrue()
    {
        // Arrange
        var repository = CreateRepository(out _);
        var booking = new Booking(Guid.NewGuid());
        await repository.AddAsync(booking);

        var processedTime = DateTime.UtcNow;
        var updatedBooking = new Booking(booking.Id, booking.EventId);
        updatedBooking.Status = BookingStatus.Confirmed;
        updatedBooking.CreatedAt = booking.CreatedAt;
        updatedBooking.ProcessedAt = processedTime;

        // Act
        var updated = await repository.UpdateAsync(updatedBooking);
        var fromRepo = await repository.GetByIdAsync(booking.Id);

        // Assert
        Assert.True(updated);
        Assert.NotNull(fromRepo);
        Assert.Equal(BookingStatus.Confirmed, fromRepo.Status);
        Assert.Equal(processedTime, fromRepo.ProcessedAt);
    }

    [Fact]
    public async Task UpdateAsync_NonExistingBooking_ReturnsFalse()
    {
        // Arrange
        var repository = CreateRepository(out _);
        var nonExisting = new Booking(Guid.NewGuid());

        // Act
        var updated = await repository.UpdateAsync(nonExisting);

        // Assert
        Assert.False(updated);
    }

    [Fact]
    public async Task DeleteAsync_ExistingId_RemovesBookingAndReturnsTrue()
    {
        // Arrange
        var repository = CreateRepository(out var storage);
        var booking = new Booking(Guid.NewGuid());
        await repository.AddAsync(booking);

        // Act
        var deleted = await repository.DeleteAsync(booking.Id);
        var afterDelete = await repository.GetByIdAsync(booking.Id);

        // Assert
        Assert.True(deleted);
        Assert.Null(afterDelete);
        Assert.Empty(storage.Bookings);
    }

    [Fact]
    public async Task DeleteAsync_NonExistingId_ReturnsFalse()
    {
        // Arrange
        var repository = CreateRepository(out _);

        // Act
        var deleted = await repository.DeleteAsync(Guid.NewGuid());

        // Assert
        Assert.False(deleted);
    }

    [Fact]
    public async Task ConcurrentAddAndRead_DoesNotThrowAndPreservesAllItems()
    {
        // Arrange
        var repository = CreateRepository(out _);
        const int count = 50;

        // Act — имитируем параллельные запросы на запись и чтение
        var writeTasks = Enumerable.Range(0, count)
            .Select(_ => repository.AddAsync(new Booking(Guid.NewGuid())));

        var readTasks = Enumerable.Range(0, count)
            .Select(_ => repository.GetAllAsync());

        await Task.WhenAll(writeTasks.Cast<Task>().Concat(readTasks));

        // Assert
        var all = (await repository.GetAllAsync()).ToList();
        Assert.Equal(count, all.Count);
    }
}