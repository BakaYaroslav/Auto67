using Auto67.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
connection.Open();
var options = new DbContextOptionsBuilder<AutoDbContext>().UseSqlite(connection).Options;
using (var context = new AutoDbContext(options))
    context.Database.EnsureCreated();

var registry = new AutoRegistry(() => new AutoDbContext(options));
registry.SaveOwner(null, " Mari Maasikas ", "+372 555 1000");
registry.SaveOwner(null, "Jaan Tamm", "+372 555 2000");
var owners = registry.Read().Owners;
var mari = owners.Single(owner => owner.FullName == "Mari Maasikas");
var jaan = owners.Single(owner => owner.FullName == "Jaan Tamm");
registry.SaveOwner(mari.Id, "Mari Mets", "+372 555 1001");
registry.SaveCar(null, "Volvo", "V60", " 123abc ", mari.Id);
ExpectRejected(() => registry.SaveCar(null, "Volvo", "V40", "123ABC", mari.Id));
registry.SaveService(null, "Õlivahetus", 49.90m);
registry.SaveService(null, "Ülevaatus", 25m);
var initial = registry.Read();
var car = initial.Cars.Single();
var oilChange = initial.Services.Single(item => item.Name == "Õlivahetus");
var inspection = initial.Services.Single(item => item.Name == "Ülevaatus");
Require(car.RegistrationNumber == "123ABC" && car.Owner.FullName == "Mari Mets", "Owner and car update");
registry.SaveCar(car.Id, "Volvo", "V60 II", "123ABC", jaan.Id);
registry.SaveService(oilChange.Id, "Mootoriõli vahetus", 59.90m);
registry.DeleteService(inspection.Id);

var april = new DateTime(2026, 4, 1);
var may = april.AddMonths(1);
var june = may.AddMonths(1);
var aprilKey = new MaintenanceKey(car.Id, oilChange.Id, april);
var mayKey = new MaintenanceKey(car.Id, oilChange.Id, may);
var juneKey = new MaintenanceKey(car.Id, oilChange.Id, june);
registry.SaveMaintenance(null, car.Id, oilChange.Id, april.AddHours(11), 10000);
registry.SaveMaintenance(null, car.Id, oilChange.Id, may, 11000);
ExpectRejected(() => registry.SaveMaintenance(null, car.Id, oilChange.Id, april, 12000));
ExpectRejected(() => registry.SaveMaintenance(mayKey, car.Id, oilChange.Id, april, 12000));
var afterConflict = registry.Read().Maintenance;
Require(afterConflict.Count == 2 && afterConflict.Any(item => MaintenanceKey.From(item) == mayKey && item.Mileage == 11000),
    "A conflicting key update must preserve the original record");
registry.SaveMaintenance(aprilKey, car.Id, oilChange.Id, april, 10100);
registry.SaveMaintenance(mayKey, car.Id, oilChange.Id, june, 12500);
var updated = registry.Read();
var newer = updated.Maintenance[0];
Require(MaintenanceKey.From(newer) == juneKey && newer.Mileage == 12500, "Update key and replace original record");
Require(newer.Car.Model == "V60 II" && newer.Service.Name == "Mootoriõli vahetus" && newer.Service.Price == 59.90m,
    "Read maintenance with related car and updated service");
Require(updated.Maintenance[1].Mileage == 10100, "Update mileage in place");
Require(updated.Cars.Single().OwnerId == jaan.Id, "Change car owner");
ExpectRejected(() => registry.DeleteService(oilChange.Id));

registry.DeleteMaintenance(juneKey);
registry.SaveCar(null, "Audi", "A4", "456DEF", jaan.Id);
var secondCar = registry.Read().Cars.Single(item => item.RegistrationNumber == "456DEF");
registry.SaveMaintenance(null, secondCar.Id, oilChange.Id, june, 15000);
registry.DeleteCar(secondCar.Id);
Require(registry.Read().Maintenance.Single().CarId == car.Id, "Deleting a car cascades only its own history");

registry.DeleteOwner(mari.Id);
Require(registry.Read().Cars.Single().Id == car.Id, "Deleting a previous owner does not remove a reassigned car");
registry.DeleteOwner(jaan.Id);
var afterOwnerDeletion = registry.Read();
Require(afterOwnerDeletion.Cars.Count == 0 && afterOwnerDeletion.Maintenance.Count == 0,
    "Deleting the current owner cascades to cars and maintenance");
registry.DeleteService(oilChange.Id);
Require(registry.Read().Services.Count == 0, "Delete an unreferenced service");
Console.WriteLine("Passed CRUD, related reads, duplicate handling, key updates and delete constraints.");

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void ExpectRejected(Action action)
{
    try
    {
        action();
    }
    catch (InvalidOperationException)
    {
        return;
    }
    throw new InvalidOperationException("The invalid change was accepted.");
}
