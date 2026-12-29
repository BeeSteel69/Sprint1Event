using Microsoft.AspNetCore.Mvc;

namespace Sprint1;

/// <summary>
/// Контроллер для работы с событиями (Event)
/// </summary>
/// <param name="_eventsService"></param>
/// <param name="_bookingService"></param>
[ApiController]
[Route("api/[controller]")]
public class EventsController(IEventService _eventsService, IBookingService _bookingService) : ControllerBase
{
    /// <summary>
    /// Получить все события
    /// </summary>
    /// <param name="title"></param>
    /// <param name="from"></param>
    /// <param name="to"></param>
    /// <param name="page"></param>
    /// <param name="pageSize"></param>
    /// <returns></returns>
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<Event>>> GetAllEventsAsync(
        [FromQuery] string? title,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        return Ok(await _eventsService.GetAllEventsAsync(title, from, to, page, pageSize));
    }

    /// <summary>
    /// Метод возвращает событие по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [Produces("application/json")]
    [HttpGet("{id:Guid}")]
    public async Task<ActionResult<Event>> GetEventAsync(Guid id)
    {
        return Ok(await _eventsService.GetEventByIdAsync(id));
    }

    /// <summary>
    /// Создать событие
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] EventDto eventDto)
    {
        return StatusCode(StatusCodes.Status201Created, await _eventsService.CreateEventAsync(eventDto));
    }

    /// <summary>
    /// Изменить событие по ID
    /// </summary>
    /// <param name="id"></param>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [HttpPut("{id:Guid}")]
    public async Task<IActionResult> UpdateAsync(Guid id, [FromBody] EventDto eventDto)
    {
        return Ok(await _eventsService.UpdateEventAsync(id, eventDto));
    }

    /// <summary>
    /// Удалить событие по ID
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpDelete("{id:Guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id)
    {
        await _eventsService.DeleteEventAsync(id);
        return NoContent();
    }
    /// <summary>
    /// Создание бронирование по id события
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpPost("{id:guid}/book")]
    [ProducesResponseType(typeof(Booking), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBooking([FromRoute] Guid id)
    {
        var booking = await _bookingService.CreateBookingAsync(id);

        var location = Url.Action(
        action: nameof(BookingsController.GetBooking),
        controller: "Bookings",
        values: new { id = booking.Id });

        return Accepted(location, booking);
    }
}