namespace Back.Models;

public class Bus
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Seats { get; set; }
    public ICollection<Trip> Trips { get; set; } = [];
}
