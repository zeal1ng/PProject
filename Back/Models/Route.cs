namespace Back.Models;

public class Route
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int FromStopId { get; set; }
    public BusStop? FromStop { get; set; }
    public int ToStopId { get; set; }
    public BusStop? ToStop { get; set; }
    public ICollection<Trip> Trips { get; set; } = [];
}
