using System.Text;
using Back.Models;
using Back.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var vitebskTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Minsk");

DateTime ToUtc(DateTime local) =>
    TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), vitebskTimeZone);

builder.Services.AddDbContext<BusDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("BusDatabase")));

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<FavoriteService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddHttpClient<VoatScheduleService>(client =>
{
    client.BaseAddress = new Uri("https://raspis.voat.by/");
    client.Timeout = TimeSpan.FromSeconds(20);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("BusSchedule/1.0 (+local)");
});
builder.Services.AddMemoryCache();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var key = builder.Configuration["Jwt:Key"]!;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BusDbContext>();
    await db.Database.MigrateAsync();

    if (await db.BusStops.AnyAsync(x => x.City == "Москва" || x.City == "Тверь"))
    {
        db.Trips.RemoveRange(db.Trips);
        db.Routes.RemoveRange(db.Routes);
        db.Buses.RemoveRange(db.Buses);
        db.BusStops.RemoveRange(db.BusStops);
        await db.SaveChangesAsync();
    }

    if (!await db.Users.AnyAsync())
    {
        db.Users.Add(new User
        {
            Email = "admin@bus.local",
            PasswordHash = PasswordService.Hash("admin123"),
            FullName = "Администратор",
            Role = "Admin"
        });
    }

    if (!await db.BusStops.AnyAsync())
    {
        db.BusStops.AddRange(
            new BusStop { Name = "Предприятие «Витебскречтранс»", City = "Витебск" },
            new BusStop { Name = "Витебская ТЭЦ", City = "Витебск" },
            new BusStop { Name = "Поликлиника №2", City = "Витебск" },
            new BusStop { Name = "Полоцкий рынок", City = "Витебск" },
            new BusStop { Name = "Автовокзал", City = "Витебск" },
            new BusStop { Name = "Железнодорожный вокзал", City = "Витебск" },
            new BusStop { Name = "Ратуша", City = "Витебск" },
            new BusStop { Name = "Площадь Ленина", City = "Витебск" },
            new BusStop { Name = "Смоленский рынок", City = "Витебск" },
            new BusStop { Name = "Посёлок Ольгово", City = "Витебск" },
            new BusStop { Name = "Тирасполь", City = "Витебск" },
            new BusStop { Name = "Котельная «Северная»", City = "Витебск" },
            new BusStop { Name = "Смоленская площадь", City = "Витебск" },
            new BusStop { Name = "Лучёса", City = "Витебск" },
            new BusStop { Name = "Мясокомбинат", City = "Витебск" },
            new BusStop { Name = "Микрорайон «Юг-7»", City = "Витебск" },
            new BusStop { Name = "Площадь Победы", City = "Витебск" },
            new BusStop { Name = "Проспект Победы", City = "Витебск" },
            new BusStop { Name = "ул. 8-я Совхозная", City = "Витебск" });
        await db.SaveChangesAsync();
    }

    async Task<BusStop> Stop(string name) => await db.BusStops.SingleAsync(x => x.Name == name);

    if (!await db.Routes.AnyAsync())
    {
        var riverTransport = await Stop("Предприятие «Витебскречтранс»");
        var olgovo = await Stop("Посёлок Ольгово");
        var tiraspol = await Stop("Тирасполь");
        var northern = await Stop("Котельная «Северная»");
        var smolenskaya = await Stop("Смоленская площадь");
        var meatPlant = await Stop("Мясокомбинат");
        var yug7 = await Stop("Микрорайон «Юг-7»");
        var sovkhoznaya = await Stop("ул. 8-я Совхозная");

        db.Routes.AddRange(
            new Back.Models.Route
            {
                Name = "№1 Предприятие «Витебскречтранс» — Посёлок Ольгово",
                FromStopId = riverTransport.Id,
                ToStopId = olgovo.Id
            },
            new Back.Models.Route
            {
                Name = "№2 Тирасполь — Котельная «Северная»",
                FromStopId = tiraspol.Id,
                ToStopId = northern.Id
            },
            new Back.Models.Route
            {
                Name = "№15 Смоленская площадь — Мясокомбинат",
                FromStopId = smolenskaya.Id,
                ToStopId = meatPlant.Id
            },
            new Back.Models.Route
            {
                Name = "№18 Микрорайон «Юг-7» — ул. 8-я Совхозная",
                FromStopId = yug7.Id,
                ToStopId = sovkhoznaya.Id
            });
        await db.SaveChangesAsync();
    }

    if (!await db.Buses.AnyAsync())
    {
        db.Buses.AddRange(
            new Bus { Number = "ВТ-101", Model = "МАЗ 203.047", Seats = 35 },
            new Bus { Number = "ВТ-102", Model = "МАЗ 105.421", Seats = 22 },
            new Bus { Number = "ВТ-115", Model = "ПАЗ 32054", Seats = 32 },
            new Bus { Number = "ВТ-118", Model = "ЛиАЗ 5292", Seats = 28 });
        await db.SaveChangesAsync();
    }

    if (!await db.Trips.AnyAsync())
    {
        var routes = await db.Routes.ToDictionaryAsync(x => x.Name);
        var buses = await db.Buses.ToDictionaryAsync(x => x.Number);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTime.UtcNow, vitebskTimeZone));
        var trips = new List<Trip>();

        void AddTrip(string routeName, string busNumber, int dayOffset, TimeOnly departure, int durationMinutes)
        {
            var departureUtc = ToUtc(today.AddDays(dayOffset).ToDateTime(departure));
            trips.Add(new Trip
            {
                RouteId = routes[routeName].Id,
                BusId = buses[busNumber].Id,
                DepartureTime = departureUtc,
                ArrivalTime = departureUtc.AddMinutes(durationMinutes),
                Price = 1.20m
            });
        }

        var schedule = new[]
        {
            (Route: "№1 Предприятие «Витебскречтранс» — Посёлок Ольгово", Bus: "ВТ-101", Duration: 35),
            (Route: "№2 Тирасполь — Котельная «Северная»", Bus: "ВТ-102", Duration: 40),
            (Route: "№15 Смоленская площадь — Мясокомбинат", Bus: "ВТ-115", Duration: 30),
            (Route: "№18 Микрорайон «Юг-7» — ул. 8-я Совхозная", Bus: "ВТ-118", Duration: 45)
        };

        foreach (var dayOffset in new[] { 0, 1 })
        {
            foreach (var item in schedule)
            {
                AddTrip(item.Route, item.Bus, dayOffset, new TimeOnly(6, 30), item.Duration);
                AddTrip(item.Route, item.Bus, dayOffset, new TimeOnly(8, 15), item.Duration);
                AddTrip(item.Route, item.Bus, dayOffset, new TimeOnly(17, 40), item.Duration);
            }
        }

        db.Trips.AddRange(trips);
        await db.SaveChangesAsync();
    }

    await db.SaveChangesAsync();
}

app.Run();
