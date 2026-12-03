using Back.DTOs;
using Back.Models;
using Back.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers;

[ApiController]
[Route("api")]
public class ScheduleController(ScheduleService service) : ControllerBase
{
    [HttpGet("schedule")]
    public async Task<IActionResult> Schedule(
        [FromQuery] DateTime? date,
        [FromQuery] int? fromStopId,
        [FromQuery] int? toStopId) =>
        Ok(await service.GetScheduleAsync(date, fromStopId, toStopId));

    [HttpGet("stops")]
    public async Task<IActionResult> Stops() => Ok(await service.GetStopsAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("stops")]
    public async Task<IActionResult> CreateStop(BusStopRequest request) =>
        Ok(await service.CreateStopAsync(request));

    [Authorize(Roles = "Admin")]
    [HttpDelete("stops/{id:int}")]
    public async Task<IActionResult> DeleteStop(int id) =>
        await service.DeleteStopAsync(id) ? NoContent() : NotFound();

    [HttpGet("buses")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Buses() => Ok(await service.GetBusesAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("buses")]
    public async Task<IActionResult> CreateBus(BusRequest request) =>
        Ok(await service.CreateBusAsync(request));

    [Authorize(Roles = "Admin")]
    [HttpDelete("buses/{id:int}")]
    public async Task<IActionResult> DeleteBus(int id) =>
        await service.DeleteBusAsync(id) ? NoContent() : NotFound();

    [HttpGet("routes")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Routes() => Ok(await service.GetRoutesAsync());

    [Authorize(Roles = "Admin")]
    [HttpPost("routes")]
    public async Task<IActionResult> CreateRoute(RouteRequest request)
    {
        var route = await service.CreateRouteAsync(request);
        return route is null ? BadRequest(new { message = "Некорректные остановки" }) : Ok(route);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("routes/{id:int}")]
    public async Task<IActionResult> DeleteRoute(int id) =>
        await service.DeleteRouteAsync(id) ? NoContent() : NotFound();

    [Authorize(Roles = "Admin")]
    [HttpPost("trips")]
    public async Task<IActionResult> CreateTrip(TripRequest request)
    {
        var trip = await service.CreateTripAsync(request);
        return trip is null ? BadRequest(new { message = "Некорректные данные рейса" }) : Ok(trip);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("trips/{id:int}")]
    public async Task<IActionResult> DeleteTrip(int id) =>
        await service.DeleteTripAsync(id) ? NoContent() : NotFound();
}
