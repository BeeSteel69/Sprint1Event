using Microsoft.AspNetCore.Mvc;

namespace Sprint1;

/// <summary>
/// Контроллер для работы с бронированием (Booking)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class BookingController(IBookingService _bookingService) : ControllerBase
{
    /// <summary>
    /// Создание бронирование по id события
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    [HttpPost]
    public async Task<IActionResult> CreateBooking(Guid eventId)
    {
        var booking = await _bookingService.CreateBookingAsync(eventId);
        var location = Url.Action("GetBooking", "Booking", new { id = booking.Id }, Request.Scheme);
        return Accepted(location, booking);
    }

    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetBooking(Guid id)
    {
        return Ok(await _bookingService.GetBookingByIdAsync(id));
    }
}
