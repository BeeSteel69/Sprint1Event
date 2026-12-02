using System.ComponentModel.DataAnnotations;

namespace Sprint1;
/// <summary>
/// Класс сервис Event (события)
/// </summary>
public class EventService : IEventService
{
    /// <summary>
    /// Коллекция для работы с событиями
    /// </summary>
    private readonly IEventRepository _eventRepository;

    /// <summary>
    /// Конструктор сервиса Event
    /// </summary>
    public EventService(IEventRepository eventRepository)
    {
        _eventRepository = eventRepository;
    }
    /// <summary>
    /// Метод получения всех событий
    /// </summary>
    /// <returns></returns>
    public async Task<PaginatedResult<Event>> GetAllEventsAsync(string? title, DateTime? from, DateTime? to, int page = 1, int pageSize = 10)
    {
        if (page < 1)
        {
            throw new ValidationException("Номер страницы (page) должен быть >= 1");
        }

        if (pageSize < 1)
        {
            throw new ValidationException("Размер страницы (pageSize) должен быть >= 1");
        }

        var query = await _eventRepository.GetAllAsync();

        if (!string.IsNullOrEmpty(title))
        {
            query = query.Where(e => e.Title.Contains(title, StringComparison.OrdinalIgnoreCase));
        }
        if (from.HasValue)
        {
            query = query.Where(e => e.StartAt.Date >= from.Value.Date);
        }
        if (to.HasValue)
        {
            query = query.Where(e => e.EndAt.Date <= to.Value.Date);
        }

        var skip = (page - 1) * pageSize;
        var total = query.Count();
        query = query.Skip(skip).Take(pageSize);

        return new PaginatedResult<Event> { Items = query.ToList(), TotalCount = total, Page = page, PageSize = pageSize };
    }

    /// <summary>
    /// Метод получения события по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<Event> GetEventByIdAsync(Guid id)
    {
        var eventItem = await _eventRepository.GetByIdAsync(id);
        return eventItem != null ? eventItem : throw new InvalidOperationException("Невозможно получить несуществующее событие");
    }

    /// <summary>
    /// Метод добавления события
    /// </summary>
    /// <param name="dto"></param>
    /// <returns></returns>
    /// <exception cref="ValidationException"></exception>
    public async Task<Event> CreateEventAsync(EventDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
        {
            throw new ValidationException("Название события обязательно для заполнения");
        }

        if (dto.StartAt is null or { Year: 1 })
        {
            throw new ValidationException("Необходимо указать время начала события");
        }

        if (dto.EndAt is null or { Year: 1 })
        {
            throw new ValidationException("Необходимо указать время окончания события");
        }

        if (dto.EndAt <= dto.StartAt)
        {
            throw new ValidationException("Дата окончания (EndAt) должна быть строго позже даты начала (StartAt)");
        }

        var newEvent = new Event(dto.Title, dto.StartAt.Value, dto.EndAt.Value, description: dto.Description);

        await _eventRepository.AddAsync(newEvent);

        return newEvent;
    }

    /// <summary>
    /// Метод изменения события по ID
    /// </summary>
    /// <param name="id"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
    /// <exception cref="ValidationException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<Event> UpdateEventAsync(Guid id, EventDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
        {
            throw new ValidationException("Название события обязательно для заполнения");
        }

        if (dto.StartAt is null or { Year: 1 })
        {
            throw new ValidationException("Необходимо указать время начала события");
        }

        if (dto.EndAt is null or { Year: 1 })
        {
            throw new ValidationException("Необходимо указать время окончания события");
        }

        if (dto.EndAt <= dto.StartAt)
        {
            throw new ValidationException("Дата окончания (EndAt) должна быть строго позже даты начала (StartAt)");
        }

        var existingEvent = await _eventRepository.GetByIdAsync(id);
        if (existingEvent == null)
        {
            throw new InvalidOperationException("Невозможно обновить несуществующее событие");
        }

        existingEvent.Title = dto.Title;
        existingEvent.Description = dto.Description;
        existingEvent.StartAt = dto.StartAt.Value;
        existingEvent.EndAt = dto.EndAt.Value;

        await _eventRepository.UpdateAsync(existingEvent);

        return existingEvent;
    }

    /// <summary>
    /// Метод удаления события по ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public async Task<bool> DeleteEventAsync(Guid id)
    {
        var existingEvent = await _eventRepository.GetByIdAsync(id);
        if (existingEvent == null)
        {
            throw new InvalidOperationException("Невозможно удалить несуществующее событие");
        }

        await _eventRepository.DeleteAsync(id);
        return true;
    }
    /// <summary>
    /// Проверка существования события
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<bool> EventExistsAsync(Guid id)
    {
        if (await _eventRepository.GetByIdAsync(id) != null) { return true; }
        
        return false;
    }
}