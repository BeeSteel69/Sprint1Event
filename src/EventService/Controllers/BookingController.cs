using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace Sprint1;

/// <summary>
/// Контроллер для работы с бронированием (Booking)
/// </summary>
/// <param name="_bookingService"></param>
[ApiController]
[Route("api/[controller]")]
public class BookingController(IBookingService _bookingService) : ControllerBase
{
    /// <summary>
    /// Получить бронь по id
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<Booking>> GetBooking(Guid id)
    {
        return Ok(await _bookingService.GetBookingByIdAsync(id));
    }
}
