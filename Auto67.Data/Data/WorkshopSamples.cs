using Auto67.Models;

namespace Auto67.Data;

public sealed class SampleImport
{
    public string Id { get; set; } = "";
}

public static class WorkshopSamples
{
    public static void Import(AutoDbContext db)
    {
        const string importId = "workshop-cars-v1";
        if (db.Set<SampleImport>().Find(importId) is not null)
            return;

        var inspection = Service("Veermiku kontroll", 49m);
        var oil = Service("Õli ja filtri vahetus", 89m);
        var tires = Service("Rehvivahetus", 58m);
        var today = DateTime.Today;
        AddCar("Volvo", "V60", "DEMO-V60", "Mari Näidis", 142800, 29, oil, inspection);
        AddCar("Volkswagen", "Golf", "DEMO-GOLF", "Kaur Näidis", 97800, 13, inspection, tires);
        AddCar("Toyota", "Corolla", "DEMO-COR", "Liis Näidis", 61300, 3, tires, oil);
        db.Add(new SampleImport { Id = importId });
        db.SaveChanges();

        Service Service(string name, decimal price) =>
            db.Services.FirstOrDefault(item => item.Name == name) ?? db.Services.Add(new Service { Name = name, Price = price }).Entity;

        void AddCar(string brand, string model, string plate, string owner, int mileage, int daysAgo, Service first, Service last)
        {
            if (db.Cars.Any(car => car.RegistrationNumber == plate))
                return;
            var car = new Car
            {
                Brand = brand, Model = model, RegistrationNumber = plate,
                Owner = new Owner { FullName = owner, Phone = "Näidis" }
            };
            car.CarServices.Add(new CarService { Service = first, Mileage = mileage - 5600, DateOfService = today.AddDays(-daysAgo - 110) });
            car.CarServices.Add(new CarService { Service = last, Mileage = mileage, DateOfService = today.AddDays(-daysAgo) });
            db.Cars.Add(car);
        }
    }
}
