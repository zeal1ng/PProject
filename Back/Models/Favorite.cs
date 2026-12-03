namespace Back.Models;

public class Favorite
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int StopId { get; set; }
    public string StopName { get; set; } = string.Empty;
    public string Transport { get; set; } = string.Empty;
    public string RouteNumber { get; set; } = string.Empty;
    public string RouteName { get; set; } = string.Empty;
    public string RouteDescription { get; set; } = string.Empty;
    public int DirectionId { get; set; }
    public string Direction { get; set; } = string.Empty;
}
