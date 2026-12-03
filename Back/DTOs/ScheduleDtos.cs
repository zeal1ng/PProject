namespace Back.DTOs;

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
