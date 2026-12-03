namespace Back.DTOs;

public record FavoriteRequest(
    int StopId,
    string StopName,
    string Transport,
    string RouteNumber,
    string RouteName,
    string RouteDescription,
    int DirectionId,
    string Direction);

public record FavoriteDto(
    int Id,
    int StopId,
    string StopName,
    string Transport,
    string RouteNumber,
    string RouteName,
    string RouteDescription,
    int DirectionId,
    string Direction);
