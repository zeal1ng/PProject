using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Back.Models;

public class BusDbContextFactory : IDesignTimeDbContextFactory<BusDbContext>
{
    public BusDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("BusDatabase")
            ?? throw new InvalidOperationException("ConnectionStrings:BusDatabase is not configured.");

        var options = new DbContextOptionsBuilder<BusDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new BusDbContext(options);
    }
}
