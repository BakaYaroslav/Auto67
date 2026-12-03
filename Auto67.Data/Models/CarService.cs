namespace Auto67.Models;

public sealed class CarService
{
    public int CarId { get; set; }
    public int ServiceId { get; set; }
    public DateTime DateOfService { get; set; }
    public int Mileage { get; set; }
    public Car Car { get; set; } = null!;
    public Service Service { get; set; } = null!;
}
