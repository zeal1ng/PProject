namespace Back.DTOs;

public record BusStopRequest(string Name, string City);
public record BusRequest(string Number, string Model, int Seats);
public record RouteRequest(string Name, int FromStopId, int ToStopId);
public record TripRequest(int RouteId, int BusId, DateTime DepartureTime, DateTime ArrivalTime, decimal Price);

public record ScheduleItemDto(
    int Id,
    string RouteName,
    string FromStop,
    string ToStop,
    string BusNumber,
    string BusModel,
    int Seats,
    DateTime DepartureTime,
    DateTime ArrivalTime,
    decimal Price);

public record VoatStopDto(int Id, string Name, string Transport);

public record VoatScheduleItemDto(
    int RouteId,
    int DirectionId,
    string RouteNumber,
    string RouteName,
    string RouteDescription,
    string Direction,
    string Time,
    string Note,
    string Transport);

public record VoatRouteOptionDto(
    int RouteId,
    int DirectionId,
    string RouteNumber,
    string RouteName,
    string RouteDescription,
    string Direction,
    string Transport);

public record VoatScheduleDto(
    VoatStopDto Stop,
    string Date,
    List<VoatScheduleItemDto> Items);

public record VoatFareDto(
    decimal? Conductor,
    decimal? Driver,
    decimal? ExpressRoute);
