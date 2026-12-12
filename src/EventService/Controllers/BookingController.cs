using Microsoft.AspNetCore.Mvc;

namespace Sprint1;

/// <summary>
/// Контроллер для работы с бронированием (Booking)
/// </summary>
/// <param name="_bookingService"></param>
[ApiController]
[Route("api/[controller]")]
public class BookingsController(IBookingService _bookingService) : ControllerBase
{
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Booking), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Booking>> GetBooking([FromRoute] Guid id)
    {
        return Ok(await _bookingService.GetBookingByIdAsync(id));
    }
}