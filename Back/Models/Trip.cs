namespace Back.Models;

public class Trip
{
    public int Id { get; set; }
    public int RouteId { get; set; }
    public Route? Route { get; set; }
    public int BusId { get; set; }
    public Bus? Bus { get; set; }
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public decimal Price { get; set; }
}
