using System.Security.Cryptography;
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
var accounts = new AccountService(() => new AutoDbContext(options));
var customerPassword = NewTestPassword();
var administratorPassword = NewTestPassword();
var differentPassword = NewTestPassword();
var client = accounts.RegisterCustomer("Kati Klient", " kati@example.test ", "555 4000", customerPassword);
var ownerAccount = accounts.RegisterCustomer("Auto Admin", "admin@example.test", "555 1000", administratorPassword);
Require(!client.IsAdministrator && !ownerAccount.IsAdministrator, "Every public registration creates a customer");
using (var context = new AutoDbContext(options))
{
    var authorizedOwner = context.Accounts.Single(account => account.Id == ownerAccount.Id);
    authorizedOwner.IsAdministrator = true;
    context.SaveChanges();
}
Require(accounts.SignIn(" ADMIN@example.test ", administratorPassword) is { IsAdministrator: true },
    "A separately provisioned administrator can sign in");
Require(accounts.SignIn("kati@example.test", differentPassword) is null, "Reject an invalid password");
Require(accounts.SignIn("unknown@example.test", customerPassword) is null, "Reject an unknown account");
ExpectRejected(() => accounts.RegisterCustomer("Duplicate", "KATI@example.test", "555 9999", customerPassword));
var secondClient = accounts.RegisterCustomer("Toni Klient", "toni@example.test", "555 5000", customerPassword);
using (var context = new AutoDbContext(options))
{
    var customerAccounts = context.Accounts.Where(account => !account.IsAdministrator).ToList();
    Require(customerAccounts.Count == 2, "Duplicate registration must not create additional accounts");
    Require(customerAccounts.All(account => account.PasswordHash.Length == 32 && account.PasswordSalt.Length == 16),
        "Persist only a password hash and salt");
    Require(!customerAccounts[0].PasswordHash.SequenceEqual(customerAccounts[1].PasswordHash),
        "Equal passwords must have distinct hashes");
    context.Accounts.Add(new Auto67.Models.Account
    {
        Email = "SECOND-ADMIN@EXAMPLE.TEST", DisplayName = "Second administrator", IsAdministrator = true,
        PasswordHash = customerAccounts[0].PasswordHash, PasswordSalt = customerAccounts[0].PasswordSalt
    });
    try
    {
        context.SaveChanges();
        throw new InvalidOperationException("The database accepted a second administrator.");
    }
    catch (DbUpdateException)
    {
        // The unique filtered index also protects concurrent first-administrator setup.
    }
}

var customerRegistry = registry.Read();
Require(customerRegistry.Owners.Count == 3, "A failed sign-up must not create an owner");
var kati = customerRegistry.Owners.Single(owner => owner.FullName == "Kati Klient");
var toni = customerRegistry.Owners.Single(owner => owner.FullName == "Toni Klient");
registry.SaveCar(null, "Honda", "Civic", "333AAA", kati.Id);
registry.SaveCar(null, "Mazda", "3", "444BBB", toni.Id);
registry.SaveService(null, "Rehvivahetus", 29.90m);
var tireService = registry.ReadPriceList().Single();
foreach (var customerCar in registry.Read().Cars)
    registry.SaveMaintenance(null, customerCar.Id, tireService.Id, april, 12000);

Require(registry.ReadCustomerHistory(client.Id).Single().Car.RegistrationNumber == "333AAA",
    "The first customer sees only their own vehicle history");
Require(registry.ReadCustomerHistory(secondClient.Id).Single().Car.RegistrationNumber == "444BBB",
    "The second customer sees only their own vehicle history");
registry.DeleteOwner(kati.Id);
Require(registry.ReadCustomerHistory(client.Id).Count == 0 &&
    accounts.SignIn("kati@example.test", customerPassword) == client, "Owner deletion removes history and preserves account access");
registry.SaveService(null, "Veermiku kontroll", 51m);
using (var context = new AutoDbContext(options))
    WorkshopSamples.Import(context);
var examples = registry.Read();
Require(examples.Cars.Count(item => item.RegistrationNumber.StartsWith("DEMO-")) == 3, "Import three example vehicles");
Require(examples.Maintenance.Count(item => item.Car.RegistrationNumber.StartsWith("DEMO-")) == 6, "Import six service records");
Require(examples.Services.Single(item => item.Name == "Veermiku kontroll").Price == 51m, "Preserve the existing service price");
registry.DeleteCar(examples.Cars.Single(item => item.RegistrationNumber == "DEMO-V60").Id);
using (var context = new AutoDbContext(options))
    WorkshopSamples.Import(context);
Require(registry.Read().Cars.Count(item => item.RegistrationNumber.StartsWith("DEMO-")) == 2, "Keep user deletions on restart");
var offered = registry.ReadPriceList().First();
var request = registry.RequestBooking(client.Id, offered.Id, " 123xyz ", DateTime.Today.AddDays(1));
Require(registry.ReadBookings(client.Id, false).Single().RegistrationNumber == "123XYZ", "Customer can submit a request without a linked car");
Require(registry.ReadBookings(secondClient.Id, false).Count == 0, "Other customers cannot see a booking");
ExpectRejected(() => registry.DecideBooking(client.Id, request, true));
ExpectRejected(() => registry.ReadBookings(client.Id, true));
registry.DecideBooking(ownerAccount.Id, request, true);
Require(registry.ReadBookings(client.Id, false).Single().Status == Auto67.Models.BookingStatus.Kinnitatud, "Customer sees workshop confirmation");
ExpectRejected(() => registry.DecideBooking(ownerAccount.Id, request, false));
var otherRequest = registry.RequestBooking(secondClient.Id, offered.Id, "456ABC", DateTime.Today.AddDays(2));
registry.DecideBooking(ownerAccount.Id, otherRequest, false);
Require(registry.ReadBookings(secondClient.Id, false).Single().Status == Auto67.Models.BookingStatus.TagasiLukatud, "Customer sees workshop rejection");
ExpectRejected(() => registry.ClaimEmail(client.Id));
var firstMail = registry.ClaimEmail(ownerAccount.Id)!;
Require(firstMail.BookingId == request && firstMail.Status == Auto67.Models.BookingStatus.Ootel, "Queue the initial request");
var separateMail = registry.ClaimEmail(ownerAccount.Id)!;
Require(separateMail.BookingId == otherRequest, "Keep decisions behind each booking's request notification");
Require(registry.ClaimEmail(ownerAccount.Id) is null, "Active deliveries cannot be claimed twice");
registry.CompleteEmail(ownerAccount.Id, firstMail.Id, Guid.NewGuid());
Require(registry.ClaimEmail(ownerAccount.Id) is null, "A stale claim cannot acknowledge delivery");
registry.CompleteEmail(ownerAccount.Id, firstMail.Id, firstMail.Claim!.Value);
var acceptedMail = registry.ClaimEmail(ownerAccount.Id)!;
Require(acceptedMail.BookingId == request && acceptedMail.Status == Auto67.Models.BookingStatus.Kinnitatud,
    "Deliver the decision after the request");
registry.CompleteEmail(ownerAccount.Id, separateMail.Id, separateMail.Claim!.Value);
Require(registry.ClaimEmail(ownerAccount.Id)!.Status == Auto67.Models.BookingStatus.TagasiLukatud, "Queue a rejection notification");
Console.WriteLine("Passed CRUD, account setup, password validation, role separation and customer history isolation.");

static string NewTestPassword() => Convert.ToHexString(RandomNumberGenerator.GetBytes(18));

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
