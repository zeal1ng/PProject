using Microsoft.EntityFrameworkCore;

namespace Back.Models;

public class BusDbContext(DbContextOptions<BusDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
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
    }
}
