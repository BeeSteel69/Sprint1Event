using System.ComponentModel.DataAnnotations;

namespace Sprint1;

/// <summary>
/// Класс Unit тестов для EventService
/// </summary>
public class EventServiceTests
{
    /// <summary>
    /// Тест успешного создания события
    /// </summary>
    [Fact]
    public async Task CreateEvent_WhenValidInput_ReturnsEvent()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var dto = new EventDto { Title = "Test", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(3), TotalSeats = 1 };
        // Act
        var result = await service.CreateEventAsync(dto);
        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test", result.Title);
    }

    /// <summary>
    /// Тест создания события с некорректными данными
    /// </summary>
    [Theory]
    [InlineData("EmptyTitle", "Название события обязательно для заполнения.")]
    [InlineData("NullStart", "Необходимо указать время начала события.")]
    [InlineData("DefaultStart", "Необходимо указать время начала события.")]
    [InlineData("NullEnd", "Необходимо указать время окончания события.")]
    [InlineData("EndBeforeStart", "Дата окончания (EndAt) должна быть строго позже даты начала (StartAt).")]
    public async Task CreateEvent_InvalidScenarios_ThrowsValidationExceptionWithExpectedMessage(string scenario, string expectedMessage)
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var validStart = new DateTime(2026, 11, 20, 10, 0, 0);
        var validEnd = new DateTime(2026, 11, 20, 12, 0, 0);

        var dto = scenario switch
        {
            "EmptyTitle" => new EventDto { Title = "", StartAt = validStart, EndAt = validEnd, TotalSeats = 1 },
            "NullStart" => new EventDto { Title = "Тест", StartAt = null, EndAt = validEnd , TotalSeats = 1 },
            "DefaultStart" => new EventDto { Title = "Тест", StartAt = default(DateTime), EndAt = validEnd, TotalSeats = 1 },
            "NullEnd" => new EventDto { Title = "Тест", StartAt = validStart, EndAt = null, TotalSeats = 1 },
            "EndBeforeStart" => new EventDto { Title = "Тест", StartAt = validEnd, EndAt = validStart, TotalSeats = 1 },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };

        // Act
        Func<Task> act = () => service.CreateEventAsync(dto);

        // Assert
        var ex = await Assert.ThrowsAsync<ValidationException>(act);

        Assert.Equal(expectedMessage, ex.Message);
    }

    /// <summary>
    /// Тест получения всех событий
    /// </summary>
    [Fact]
    public async Task GetAllEvents_ReturnsAllStoredEvents()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var dto = new EventDto { Title = "Test", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(10), TotalSeats = 1, Description = "TestDesc" };
        
        // Act
        await service.CreateEventAsync(dto);
        var events = await service.GetAllEventsAsync(null, null, null);

        // Assert
        Assert.Single(events.Items);
        Assert.Equal("Test", events.Items[0].Title);
    }

    /// <summary>
    /// Тест получения события по ID
    /// </summary>
    [Fact]
    public async Task GetEventById_ExistingId_ReturnsEvent()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var dto = new EventDto { Title = "Test1", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(10), TotalSeats = 1, Description = "TestDesc" };
        var created = await service.CreateEventAsync(dto);

        // Act
        var result = await service.GetEventByIdAsync(created.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(created.Id, result.Id);
        Assert.Equal("Test1", result.Title);
    }

    /// <summary>
    /// Тест получения несуществующего события по ID
    /// </summary>
    [Fact]
    public async Task GetEventById_NonExistingId_ThrowsInvalidOperationExceptionWithExpectedMessage()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var nonExistentId = Guid.NewGuid();

        // Act
        Func<Task> act = () => service.GetEventByIdAsync(nonExistentId);

        // Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Equal("Невозможно получить несуществующее событие.", ex.Message);
    }

    /// <summary>
    /// Тест обновления существующего события
    /// </summary>
    [Fact]
    public async Task UpdateEvent_ExistingId_UpdatesData()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var dto = new EventDto { Title = "Old", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(1) , TotalSeats = 1 };
        var created = await service.CreateEventAsync(dto);
        var updateDto = new EventDto { Title = "New", StartAt = created.StartAt, EndAt = created.EndAt, TotalSeats =  created.TotalSeats };
        // Act
        var result = await service.UpdateEventAsync(created.Id, updateDto);
        // Assert
        Assert.NotNull(result);
        Assert.Equal("New", (await service.GetEventByIdAsync(created.Id)).Title);
    }

    /// <summary>
    /// Тест обновления несуществующего события
    /// </summary>
    [Fact]
    public async Task UpdateEvent_NonExistingId_ThrowsInvalidOperationExceptionWithExpectedMessage()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var dto = new EventDto { Title = "New Event", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(1) , TotalSeats = 1 };
        var nonExistentId = Guid.NewGuid();
        var initialCount = (await service.GetAllEventsAsync(null, null, null)).Items.Count;

        // Act
        Func<Task> act = () => service.UpdateEventAsync(nonExistentId, dto);

        // Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Equal("Невозможно обновить несуществующее событие.", ex.Message);
        Assert.Equal(initialCount, (await service.GetAllEventsAsync(null, null, null)).Items.Count);
    }

    /// <summary>
    /// Тест обновления события с некорректными данными
    /// </summary>
    [Theory]
    [InlineData("EmptyTitle", "Название события обязательно для заполнения.")]
    [InlineData("NullStart", "Необходимо указать время начала события.")]
    [InlineData("DefaultStart", "Необходимо указать время начала события.")]
    [InlineData("NullEnd", "Необходимо указать время окончания события.")]
    [InlineData("EndBeforeStart", "Дата окончания (EndAt) должна быть строго позже даты начала (StartAt).")]
    public async Task UpdateEvent_InvalidDates_ThrowsValidationOperationExceptionWithExpectedMessage(string scenario, string expectedMessage)
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var originalDto = new EventDto { Title = "Old", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(1), TotalSeats = 1 };
        var created = await service.CreateEventAsync(originalDto);
        var validStart = new DateTime(2026, 11, 20, 10, 0, 0);
        var validEnd = new DateTime(2026, 11, 20, 12, 0, 0);
        var invalidDto = scenario switch
        {
            "EmptyTitle" => new EventDto { Title = "", StartAt = validStart, EndAt = validEnd, TotalSeats = 1 },
            "NullStart" => new EventDto { Title = "Тест", StartAt = null, EndAt = validEnd, TotalSeats = 1 },
            "DefaultStart" => new EventDto { Title = "Тест", StartAt = default(DateTime), EndAt = validEnd, TotalSeats = 1 },
            "NullEnd" => new EventDto { Title = "Тест", StartAt = validStart, EndAt = null, TotalSeats = 1 },
            "EndBeforeStart" => new EventDto { Title = "Тест", StartAt = validEnd, EndAt = validStart, TotalSeats = 1 },
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        // Act
        Func<Task> act = () => service.UpdateEventAsync(created.Id, invalidDto);

        // Assert
        var ex = await Assert.ThrowsAsync<ValidationException>(act);
        Assert.Equal(expectedMessage, ex.Message);
    }

    /// <summary>
    /// Тест удаления существующего события
    /// </summary>
    [Fact]
    public async Task DeleteEvent_ExistingId_RemovesEventAndReturnsFailure()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var dto = new EventDto { Title = "DeleteTest", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(2), TotalSeats = 1 };
        var created = await service.CreateEventAsync(dto);

        // Act
        var result = await service.DeleteEventAsync(created.Id);
        var allEvents = await service.GetAllEventsAsync(null, null, null);

        // Assert
        Assert.True(result);
        Assert.Empty(allEvents.Items);
    }

    /// <summary>
    /// Тест удаления несуществующего события
    /// </summary>
    [Fact]
    public async Task DeleteEvent_NonExistingId_ThrowsInvalidOperationExceptionWithExpectedMessage()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var dto = new EventDto { Title = "DeleteTest", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(2), TotalSeats = 1 };
        var nonExistentId = Guid.NewGuid();
        await service.CreateEventAsync(dto);

        // Act
        Func<Task> act = () => service.DeleteEventAsync(nonExistentId);

        // Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(act);
        var allEvents = await service.GetAllEventsAsync(null, null, null);
        Assert.Equal("Невозможно удалить несуществующее событие.", ex.Message);
        Assert.Single(allEvents.Items);
    }

    /// <summary>
    /// Тест фильтрации по названию
    /// </summary>
    [Fact]
    public async Task GetAllEvents_WithTitleFilter_ReturnsMatchingEvents()
    {
        //Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        await service.CreateEventAsync(new EventDto { Title = "Event Small", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(2), TotalSeats = 1 });
        await service.CreateEventAsync(new EventDto { Title = "Event Big", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(2), TotalSeats = 1 });
        await service.CreateEventAsync(new EventDto { Title = "Event BiggieSmalls", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(2), TotalSeats = 1 });
        
        // Act
        var result = await service.GetAllEventsAsync("small", null, null);

        // Assert
        Assert.Equal(2, result.Items.Count);
        Assert.Contains(result.Items, e => e.Title.Equals("Event Small", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Items, e => e.Title.Equals("Event BiggieSmalls", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Тест фильтрации по датам 
    /// </summary>
    [Fact]
    public async Task GetFilteredEvents_ByDateRange_ReturnsCorrectEvents()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        var baseTime = DateTime.Now.Date;
        await service.CreateEventAsync(new EventDto { Title = "Before", StartAt = baseTime.AddDays(-2), EndAt = baseTime.AddDays(-1), TotalSeats = 1 });
        await service.CreateEventAsync(new EventDto { Title = "Inside", StartAt = baseTime.AddDays(-1), EndAt = baseTime.AddDays(1), TotalSeats = 1 });
        await service.CreateEventAsync(new EventDto { Title = "After", StartAt = baseTime.AddDays(2), EndAt = baseTime.AddDays(3), TotalSeats = 1 });
        var startDate = baseTime.AddDays(-1);
        var endDate = baseTime.AddDays(1);

        // Act
        var result = await service.GetAllEventsAsync(null, startDate, endDate);

        // Assert
        Assert.Single(result.Items);
        Assert.Equal("Inside", result.Items[0].Title);
    }

    /// <summary>
    /// Тест пагинации событий
    /// </summary>
    [Fact]
    public async Task GetPagedEvents_ReturnsCorrectPage()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        for (int i = 0; i < 25; i++)
            await service.CreateEventAsync(new EventDto { Title = $"Event {i}", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(1), TotalSeats = 1 });
        int page = 2, pageSize = 10;

        // Act
        var result = await service.GetAllEventsAsync(null, null, null, page, pageSize);

        // Assert
        Assert.Equal(10, result.Items.Count);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(page, result.Page);
        Assert.Equal(pageSize, result.PageSize);
        Assert.Equal("Event 10", result.Items[0].Title);
    }

    /// <summary>
    /// Тест комбинированной фильтрация
    /// </summary>
    [Fact]
    public async Task GetFilteredEvents_CombinedFilters_AppliesAllConditions()
    {
        // Arrange
        var memoryStorage = new InMemoryStorage();
        var eventRepository = new InMemoryEventRepository(memoryStorage);
        var service = new EventService(eventRepository);
        await service.CreateEventAsync(new EventDto { Title = "Match", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(1), TotalSeats = 1 });
        await service.CreateEventAsync(new EventDto { Title = "NoTitle", StartAt = DateTime.Now, EndAt = DateTime.Now.AddHours(1), TotalSeats = 1 });
        await service.CreateEventAsync(new EventDto { Title = "Match", StartAt = DateTime.Now.AddDays(-5), EndAt = DateTime.Now.AddDays(-4), TotalSeats = 1 });

        // Act
        var result = await service.GetAllEventsAsync("match", DateTime.Now.Date, DateTime.Now.AddHours(1), 1, 10);

        // Assert
        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("Match", result.Items[0].Title);
    }
}