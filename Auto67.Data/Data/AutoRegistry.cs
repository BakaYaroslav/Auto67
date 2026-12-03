using Auto67.Models;
using Microsoft.EntityFrameworkCore;

namespace Auto67.Data;

public readonly record struct MaintenanceKey(int CarId, int ServiceId, DateTime DateOfService)
{
    public static MaintenanceKey From(CarService item) => new(item.CarId, item.ServiceId, item.DateOfService);
}

public sealed record RegistrySnapshot(List<Owner> Owners, List<Car> Cars, List<Service> Services, List<CarService> Maintenance);

public sealed record BookingSummary(int Id, DateTime RequestedDate, string RegistrationNumber, string ServiceName, decimal Price, string Email, BookingStatus Status);

public sealed class AutoRegistry(Func<AutoDbContext> openContext)
{
    public const decimal MaximumPrice = 9999999999999999.99m;

    public RegistrySnapshot Read()
    {
        using var db = openContext();
        return new RegistrySnapshot(
            db.Owners.AsNoTracking().OrderBy(item => item.FullName).ThenBy(item => item.Id).ToList(),
            db.Cars.AsNoTracking().Include(item => item.Owner).OrderBy(item => item.RegistrationNumber).ToList(),
            db.Services.AsNoTracking().OrderBy(item => item.Name).ThenBy(item => item.Id).ToList(),
            db.CarServices.AsNoTracking().Include(item => item.Car).Include(item => item.Service)
                .OrderByDescending(item => item.DateOfService)
                .ThenBy(item => item.Car.RegistrationNumber)
                .ThenBy(item => item.Service.Name)
                .ThenBy(item => item.ServiceId)
                .ToList());
    }

    public int RequestBooking(int accountId, int serviceId, string registrationNumber, DateTime requestedDate)
    {
        var plate = registrationNumber.Trim().ToUpperInvariant();
        if (plate.Length is 0 or > 20 || requestedDate.Date < DateTime.Today)
            throw new ArgumentException("Sisesta registreerimisnumber ja vali tänane või hilisem kuupäev.");
        using var db = openContext();
        var service = Find(db.Services, serviceId);
        var booking = new Booking
        {
            AccountId = accountId, ServiceName = service.Name, Price = service.Price,
            RegistrationNumber = plate, RequestedDate = requestedDate.Date, Status = BookingStatus.Ootel
        };
        db.BookingEmails.Add(new BookingMail { Booking = booking, Status = booking.Status, AvailableUtc = DateTime.UtcNow });
        db.SaveChanges();
        return booking.Id;
    }

    public List<BookingSummary> ReadBookings(int accountId, bool workshop)
    {
        using var db = openContext();
        var query = db.Bookings.AsNoTracking();
        if (workshop)
            RequireAdministrator(db, accountId);
        else
            query = query.Where(item => item.AccountId == accountId);
        return query.OrderBy(item => item.Status).ThenBy(item => item.RequestedDate).ThenBy(item => item.Id)
            .Select(item => new BookingSummary(item.Id, item.RequestedDate, item.RegistrationNumber, item.ServiceName,
                item.Price, item.Account.Email, item.Status)).ToList();
    }

    public void DecideBooking(int administratorId, int bookingId, bool accept)
    {
        using var db = openContext();
        RequireAdministrator(db, administratorId);
        var status = accept ? BookingStatus.Kinnitatud : BookingStatus.TagasiLukatud;
        using var transaction = db.Database.BeginTransaction();
        if (db.Bookings.Where(item => item.Id == bookingId && item.Status == BookingStatus.Ootel)
            .ExecuteUpdate(setters => setters.SetProperty(item => item.Status, status)) != 1)
            throw new InvalidOperationException("Taotlus on juba läbi vaadatud.");
        db.BookingEmails.Add(new BookingMail { BookingId = bookingId, Status = status, AvailableUtc = DateTime.UtcNow });
        db.SaveChanges();
        transaction.Commit();
    }

    public BookingMail? ClaimEmail(int administratorId)
    {
        using var db = openContext();
        RequireAdministrator(db, administratorId);
        var now = DateTime.UtcNow;
        var ready = db.BookingEmails.Where(mail => mail.AvailableUtc <= now &&
            !db.BookingEmails.Any(previous => previous.BookingId == mail.BookingId && previous.Id < mail.Id));
        var id = ready.OrderBy(mail => mail.Id).Select(mail => (int?)mail.Id).FirstOrDefault();
        if (id is null)
            return null;
        var token = Guid.NewGuid();
        if (ready.Where(mail => mail.Id == id).ExecuteUpdate(update => update
            .SetProperty(mail => mail.Claim, token).SetProperty(mail => mail.AvailableUtc, now.AddMinutes(5))) == 0)
            return null;
        return db.BookingEmails.Include(mail => mail.Booking).ThenInclude(booking => booking.Account)
            .Single(mail => mail.Id == id && mail.Claim == token);
    }

    public void CompleteEmail(int administratorId, int id, Guid claim)
    {
        using var db = openContext();
        RequireAdministrator(db, administratorId);
        db.BookingEmails.Where(mail => mail.Id == id && mail.Claim == claim).ExecuteDelete();
    }

    private static void RequireAdministrator(AutoDbContext db, int accountId)
    {
        if (!db.Accounts.Any(item => item.Id == accountId && item.IsAdministrator))
            throw new InvalidOperationException("Selleks toiminguks on vaja administraatori õigusi.");
    }

    public List<Service> ReadPriceList()
    {
        using var db = openContext();
        return db.Services.AsNoTracking().OrderBy(item => item.Name).ThenBy(item => item.Id).ToList();
    }

    public List<CarService> ReadCustomerHistory(int accountId)
    {
        using var db = openContext();
        return db.CarServices.AsNoTracking().Include(item => item.Car).Include(item => item.Service)
            .Where(item => db.Accounts.Any(account => account.Id == accountId && account.OwnerId == item.Car.OwnerId))
            .OrderByDescending(item => item.DateOfService).ThenBy(item => item.Car.RegistrationNumber).ToList();
    }

    public void SaveOwner(int? id, string fullName, string phone)
    {
        using var db = openContext();
        var owner = FindOrAdd(db.Owners, id);
        owner.FullName = RequiredText(fullName, 120, "Täisnimi");
        owner.Phone = RequiredText(phone, 40, "Telefon");
        db.SaveChanges();
    }

    public void SaveCar(int? id, string brand, string model, string registrationNumber, int ownerId)
    {
        using var db = openContext();
        var car = FindOrAdd(db.Cars, id);
        var plate = RequiredText(registrationNumber, 20, "Registreerimisnumber").ToUpperInvariant();
        if (db.Cars.Any(item => item.RegistrationNumber == plate && item.Id != id))
            throw new InvalidOperationException("Selle registreerimisnumbriga auto on juba olemas.");
        Find(db.Owners, ownerId);
        car.Brand = RequiredText(brand, 60, "Mark");
        car.Model = RequiredText(model, 60, "Mudel");
        car.RegistrationNumber = plate;
        car.OwnerId = ownerId;
        db.SaveChanges();
    }

    public void SaveService(int? id, string name, decimal price)
    {
        if (price < 0 || price > MaximumPrice || decimal.Round(price, 2) != price)
            throw new ArgumentException("Hind peab olema mittenegatiivne ja kuni kahe komakohaga.");

        using var db = openContext();
        var service = FindOrAdd(db.Services, id);
        service.Name = RequiredText(name, 120, "Teenuse nimi");
        service.Price = price;
        db.SaveChanges();
    }

    public void SaveMaintenance(MaintenanceKey? original, int carId, int serviceId, DateTime date, int mileage)
    {
        if (mileage < 0)
            throw new ArgumentException("Läbisõit peab olema mittenegatiivne.");

        var key = new MaintenanceKey(carId, serviceId, date.Date);
        using var db = openContext();
        var existing = original.HasValue ? FindMaintenance(db, original.Value) : null;
        if (existing is not null && original == key)
        {
            existing.Mileage = mileage;
        }
        else
        {
            if (db.CarServices.Find(key.CarId, key.ServiceId, key.DateOfService) is not null)
                throw new InvalidOperationException("Selle auto ja teenuse kohta on samal kuupäeval juba hoolduskirje.");

            Find(db.Cars, carId);
            Find(db.Services, serviceId);

            // EF Core does not modify primary key properties. Replace the row in one SaveChanges.
            if (existing is not null)
                db.CarServices.Remove(existing);

            db.CarServices.Add(new CarService
            {
                CarId = key.CarId,
                ServiceId = key.ServiceId,
                DateOfService = key.DateOfService,
                Mileage = mileage
            });
        }
        db.SaveChanges();
    }

    public void DeleteOwner(int id)
    {
        using var db = openContext();
        db.Owners.Remove(Find(db.Owners, id));
        db.SaveChanges();
    }

    public void DeleteCar(int id)
    {
        using var db = openContext();
        db.Cars.Remove(Find(db.Cars, id));
        db.SaveChanges();
    }

    public void DeleteService(int id)
    {
        using var db = openContext();
        var service = Find(db.Services, id);
        if (db.CarServices.Any(item => item.ServiceId == id))
            throw new InvalidOperationException("Teenust kasutavad hoolduskirjed. Eemalda või muuda need esmalt.");
        db.Services.Remove(service);
        db.SaveChanges();
    }

    public void DeleteMaintenance(MaintenanceKey key)
    {
        using var db = openContext();
        db.CarServices.Remove(FindMaintenance(db, key));
        db.SaveChanges();
    }

    private static T Find<T>(DbSet<T> items, int id) where T : class =>
        items.Find(id) ?? throw new InvalidOperationException("Kirjet ei leitud. Värskenda andmeid ja proovi uuesti.");

    private static T FindOrAdd<T>(DbSet<T> items, int? id) where T : class, new() =>
        id.HasValue ? Find(items, id.Value) : items.Add(new T()).Entity;

    private static CarService FindMaintenance(AutoDbContext db, MaintenanceKey key) =>
        db.CarServices.Find(key.CarId, key.ServiceId, key.DateOfService)
            ?? throw new InvalidOperationException("Hoolduskirjet ei leitud. Värskenda andmeid ja proovi uuesti.");

    private static string RequiredText(string value, int limit, string field)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0 || trimmed.Length > limit)
            throw new ArgumentException($"{field} peab sisaldama 1–{limit} märki.");
        return trimmed;
    }
}
