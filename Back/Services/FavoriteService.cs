using Back.DTOs;
using Back.Models;
using Microsoft.EntityFrameworkCore;

namespace Back.Services;

public class FavoriteService(BusDbContext db)
{
    public async Task<List<FavoriteDto>> GetAsync(int userId) =>
        await db.Favorites
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.StopName)
            .ThenBy(x => x.RouteNumber)
            .Select(x => Map(x))
            .ToListAsync();

    public async Task<FavoriteDto> AddAsync(int userId, FavoriteRequest request)
    {
        var existing = await db.Favorites.FirstOrDefaultAsync(x =>
            x.UserId == userId &&
            x.StopId == request.StopId &&
            x.Transport == request.Transport &&
            x.RouteNumber == request.RouteNumber &&
            x.DirectionId == request.DirectionId);

        if (existing is not null)
            return Map(existing);

        var favorite = new Favorite
        {
            UserId = userId,
            StopId = request.StopId,
            StopName = request.StopName.Trim(),
            Transport = request.Transport,
            RouteNumber = request.RouteNumber,
            RouteName = request.RouteName,
            RouteDescription = request.RouteDescription,
            DirectionId = request.DirectionId,
            Direction = request.Direction
        };

        db.Favorites.Add(favorite);
        await db.SaveChangesAsync();
        return Map(favorite);
    }

    public async Task<bool> DeleteAsync(int userId, int id)
    {
        var favorite = await db.Favorites.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (favorite is null)
            return false;

        db.Favorites.Remove(favorite);
        await db.SaveChangesAsync();
        return true;
    }

    private static FavoriteDto Map(Favorite x) =>
        new(x.Id, x.StopId, x.StopName, x.Transport, x.RouteNumber, x.RouteName, x.RouteDescription, x.DirectionId, x.Direction);
}
