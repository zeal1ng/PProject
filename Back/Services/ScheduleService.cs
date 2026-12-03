using Back.DTOs;
using Back.Models;
using Microsoft.EntityFrameworkCore;

namespace Back.Services;

public class ScheduleService(BusDbContext db)
{
    public async Task<List<ScheduleItemDto>> GetScheduleAsync(
        DateTime? date,
        int? fromStopId,
        int? toStopId)
    {
        var query = db.Trips
            .Include(x => x.Route)!
            .ThenInclude(x => x!.FromStop)
            .Include(x => x.Route)!
            .ThenInclude(x => x!.ToStop)
            .Include(x => x.Bus)
            .AsQueryable();

        if (date.HasValue)
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Minsk");
            var localDate = DateTime.SpecifyKind(date.Value.Date, DateTimeKind.Unspecified);
            var start = TimeZoneInfo.ConvertTimeToUtc(localDate, timeZone);
            var end = TimeZoneInfo.ConvertTimeToUtc(localDate.AddDays(1), timeZone);
            query = query.Where(x => x.DepartureTime >= start && x.DepartureTime < end);
        }

        if (fromStopId.HasValue)
            query = query.Where(x => x.Route!.FromStopId == fromStopId.Value);
        if (toStopId.HasValue)
            query = query.Where(x => x.Route!.ToStopId == toStopId.Value);

        return await query
            .OrderBy(x => x.DepartureTime)
            .Select(x => new ScheduleItemDto(
                x.Id,
                x.Route!.Name,
                x.Route.FromStop!.Name,
                x.Route.ToStop!.Name,
                x.Bus!.Number,
                x.Bus.Model,
                x.Bus.Seats,
                x.DepartureTime,
                x.ArrivalTime,
                x.Price))
            .ToListAsync();
    }

    public async Task<List<BusStop>> GetStopsAsync() =>
        await db.BusStops.OrderBy(x => x.City).ThenBy(x => x.Name).ToListAsync();

    public async Task<BusStop> CreateStopAsync(BusStopRequest request)
    {
        var stop = new BusStop { Name = request.Name.Trim(), City = request.City.Trim() };
        db.BusStops.Add(stop);
        await db.SaveChangesAsync();
        return stop;
    }

    public async Task<bool> DeleteStopAsync(int id)
    {
        var stop = await db.BusStops.FindAsync(id);
        if (stop is null) return false;
        db.BusStops.Remove(stop);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Bus>> GetBusesAsync() =>
        await db.Buses.OrderBy(x => x.Number).ToListAsync();

    public async Task<Bus> CreateBusAsync(BusRequest request)
    {
        var bus = new Bus
        {
            Number = request.Number.Trim(),
            Model = request.Model.Trim(),
            Seats = request.Seats
        };
        db.Buses.Add(bus);
        await db.SaveChangesAsync();
        return bus;
    }

    public async Task<bool> DeleteBusAsync(int id)
    {
        var bus = await db.Buses.FindAsync(id);
        if (bus is null) return false;
        db.Buses.Remove(bus);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<Models.Route>> GetRoutesAsync() =>
        await db.Routes.Include(x => x.FromStop).Include(x => x.ToStop).ToListAsync();

    public async Task<Models.Route?> CreateRouteAsync(RouteRequest request)
    {
        if (!await db.BusStops.AnyAsync(x => x.Id == request.FromStopId) ||
            !await db.BusStops.AnyAsync(x => x.Id == request.ToStopId) ||
            request.FromStopId == request.ToStopId)
            return null;

        var route = new Models.Route
        {
            Name = request.Name.Trim(),
            FromStopId = request.FromStopId,
            ToStopId = request.ToStopId
        };
        db.Routes.Add(route);
        await db.SaveChangesAsync();
        return await db.Routes.Include(x => x.FromStop).Include(x => x.ToStop).SingleAsync(x => x.Id == route.Id);
    }

    public async Task<bool> DeleteRouteAsync(int id)
    {
        var route = await db.Routes.FindAsync(id);
        if (route is null) return false;
        db.Routes.Remove(route);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<Trip?> CreateTripAsync(TripRequest request)
    {
        if (!await db.Routes.AnyAsync(x => x.Id == request.RouteId) ||
            !await db.Buses.AnyAsync(x => x.Id == request.BusId) ||
            request.ArrivalTime <= request.DepartureTime ||
            request.Price < 0)
            return null;

        var trip = new Trip
        {
            RouteId = request.RouteId,
            BusId = request.BusId,
            DepartureTime = DateTime.SpecifyKind(request.DepartureTime, DateTimeKind.Utc),
            ArrivalTime = DateTime.SpecifyKind(request.ArrivalTime, DateTimeKind.Utc),
            Price = request.Price
        };
        db.Trips.Add(trip);
        await db.SaveChangesAsync();
        return trip;
    }

    public async Task<bool> DeleteTripAsync(int id)
    {
        var trip = await db.Trips.FindAsync(id);
        if (trip is null) return false;
        db.Trips.Remove(trip);
        await db.SaveChangesAsync();
        return true;
    }
}
