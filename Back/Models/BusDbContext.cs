using Microsoft.EntityFrameworkCore;

namespace Back.Models;

public class BusDbContext(DbContextOptions<BusDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<BusStop> BusStops => Set<BusStop>();
    public DbSet<Route> Routes => Set<Route>();
    public DbSet<Bus> Buses => Set<Bus>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Favorite> Favorites => Set<Favorite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(x => x.Email).IsUnique();

        modelBuilder.Entity<Favorite>()
            .HasIndex(x => new { x.UserId, x.StopId, x.Transport, x.RouteNumber, x.DirectionId })
            .IsUnique();

        modelBuilder.Entity<Favorite>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Route>()
            .HasOne(x => x.FromStop)
            .WithMany()
            .HasForeignKey(x => x.FromStopId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Route>()
            .HasOne(x => x.ToStop)
            .WithMany()
            .HasForeignKey(x => x.ToStopId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Trip>()
            .Property(x => x.Price)
            .HasPrecision(10, 2);
    }
}
