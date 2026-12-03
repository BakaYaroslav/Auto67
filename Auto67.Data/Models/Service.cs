namespace Auto67.Models;

public sealed class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public ICollection<CarService> CarServices { get; set; } = new List<CarService>();
}
