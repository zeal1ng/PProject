using System.Globalization;
using Back.Services;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers;

[ApiController]
[Route("api/voat")]
public class VoatController(VoatScheduleService service) : ControllerBase
{
    private static readonly TimeZoneInfo Minsk = TimeZoneInfo.FindSystemTimeZoneById("Europe/Minsk");

    [HttpGet("stops")]
    public async Task<IActionResult> Stops([FromQuery] string? search = null) =>
        Ok(await service.GetStopsAsync(search));

    [HttpGet("routes")]
    public async Task<IActionResult> Routes([FromQuery] int stopId)
    {
        if (stopId <= 0)
            return BadRequest(new { message = "Укажите остановку" });

        var routes = await service.GetRoutesAsync(stopId);
        return routes is null ? NotFound(new { message = "Остановка не найдена" }) : Ok(routes);
    }

    [HttpGet("fare")]
    public async Task<IActionResult> Fare()
    {
        var fare = await service.GetFareAsync();
        return fare is null
            ? NotFound(new { message = "Не удалось получить стоимость проезда" })
            : Ok(fare);
    }

    [HttpGet("schedule")]
    public async Task<IActionResult> Schedule(
        [FromQuery] int stopId,
        [FromQuery] string? date = null,
        [FromQuery] int? direction = null,
        [FromQuery] int? routeId = null)
    {
        if (stopId <= 0)
            return BadRequest(new { message = "Укажите остановку" });

        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var selectedDate))
            selectedDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTime.UtcNow, Minsk));

        var schedule = await service.GetScheduleAsync(stopId, selectedDate, direction, routeId);
        return schedule is null ? NotFound(new { message = "Остановка не найдена" }) : Ok(schedule);
    }
}
