using Auto67.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Auto67.Data;

public sealed class AutoDbContext : DbContext
{
    private const string LocalDbConnection =
        @"Server=(localdb)\MSSQLLocalDB;Database=AutodJaOmanikud;Trusted_Connection=True;TrustServerCertificate=True";

    public AutoDbContext() { }

    public AutoDbContext(DbContextOptions<AutoDbContext> options) : base(options) { }

    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<CarService> CarServices => Set<CarService>();
    public DbSet<BookingMail> BookingEmails => Set<BookingMail>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var connection = Environment.GetEnvironmentVariable("AUTOD_CONNECTION_STRING");
            optionsBuilder.UseSqlServer(string.IsNullOrWhiteSpace(connection) ? LocalDbConnection : connection)
                .UseSeeding((context, _) => WorkshopSamples.Import((AutoDbContext)context));
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SampleImport>().Property(item => item.Id).HasMaxLength(60);
        modelBuilder.Entity<Booking>().Property(item => item.Price).HasPrecision(18, 2);
        modelBuilder.Entity<Booking>().HasOne(item => item.Account).WithMany().HasForeignKey(item => item.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
        var account = modelBuilder.Entity<Account>();
        account.Property(item => item.Email).HasMaxLength(254).IsRequired();
        account.Property(item => item.DisplayName).HasMaxLength(120).IsRequired();
        account.Property(item => item.PasswordSalt).HasMaxLength(16).IsRequired();
        account.Property(item => item.PasswordHash).HasMaxLength(32).IsRequired();
        account.HasIndex(item => item.Email).IsUnique();
        account.HasIndex(item => item.IsAdministrator).IsUnique().HasFilter("[IsAdministrator] = 1");
        account.HasOne(item => item.Owner).WithMany().HasForeignKey(item => item.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        var owner = modelBuilder.Entity<Owner>();
        owner.Property(item => item.FullName).HasMaxLength(120).IsRequired();
        owner.Property(item => item.Phone).HasMaxLength(40).IsRequired();

        var car = modelBuilder.Entity<Car>();
        car.Property(item => item.Brand).HasMaxLength(60).IsRequired();
        car.Property(item => item.Model).HasMaxLength(60).IsRequired();
        car.Property(item => item.RegistrationNumber).HasMaxLength(20).IsRequired();
        car.HasIndex(item => item.RegistrationNumber).IsUnique();
        car.HasOne(item => item.Owner).WithMany(item => item.Cars).HasForeignKey(item => item.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        var service = modelBuilder.Entity<Service>();
        service.Property(item => item.Name).HasMaxLength(120).IsRequired();
        service.Property(item => item.Price).HasPrecision(18, 2);

        var maintenance = modelBuilder.Entity<CarService>();
        maintenance.HasKey(item => new { item.CarId, item.ServiceId, item.DateOfService });
        maintenance.HasOne(item => item.Car).WithMany(item => item.CarServices).HasForeignKey(item => item.CarId)
            .OnDelete(DeleteBehavior.Cascade);
        maintenance.HasOne(item => item.Service).WithMany(item => item.CarServices).HasForeignKey(item => item.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AutoDbContextFactory : IDesignTimeDbContextFactory<AutoDbContext>
{
    public AutoDbContext CreateDbContext(string[] args) => new();
}
