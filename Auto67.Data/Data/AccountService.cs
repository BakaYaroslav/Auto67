using System.Net.Mail;
using System.Security.Cryptography;
using Auto67.Models;
using Microsoft.EntityFrameworkCore;

namespace Auto67.Data;

public sealed record AccountSession(int Id, string DisplayName, bool IsAdministrator);

public sealed class AccountService(Func<AutoDbContext> openContext)
{
    private const int PasswordIterations = 600_000;

    public bool HasAdministrator()
    {
        using var db = openContext();
        return db.Accounts.Any(account => account.IsAdministrator);
    }

    public AccountSession CreateAdministrator(string name, string email, string password)
    {
        using var db = openContext();
        if (db.Accounts.Any(account => account.IsAdministrator))
            throw new InvalidOperationException("Administraatori konto on juba loodud.");

        var account = NewAccount(name, email, password);
        account.IsAdministrator = true;
        return SaveAccount(db, account);
    }

    public AccountSession RegisterCustomer(string name, string email, string phone, string password)
    {
        using var db = openContext();
        var account = NewAccount(name, email, password);
        phone = phone.Trim();
        if (phone.Length is 0 or > 40)
            throw new ArgumentException("Sisesta telefoninumber (kuni 40 märki).");
        account.Owner = new Owner { FullName = account.DisplayName, Phone = phone };
        return SaveAccount(db, account);
    }

    public AccountSession? SignIn(string email, string password)
    {
        if (password.Length > 128)
            return null;

        var normalizedEmail = email.Trim().ToUpperInvariant();
        using var db = openContext();
        var account = db.Accounts.AsNoTracking().SingleOrDefault(item => item.Email == normalizedEmail);
        // Keep password verification work comparable for existing and unknown addresses.
        var hash = HashPassword(password, account?.PasswordSalt ?? new byte[16]);
        return account is not null && CryptographicOperations.FixedTimeEquals(account.PasswordHash, hash)
            ? Session(account)
            : null;
    }

    private static Account NewAccount(string name, string email, string password)
    {
        name = name.Trim();
        email = email.Trim();
        if (name.Length is 0 or > 120)
            throw new ArgumentException("Sisesta oma nimi (kuni 120 märki).");
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ArgumentException("Sisesta kehtiv e-posti aadress.");
        if (password.Length is < 10 or > 128 || string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Parool peab sisaldama 10–128 märki.");

        var salt = RandomNumberGenerator.GetBytes(16);
        return new Account
        {
            Email = email.ToUpperInvariant(),
            DisplayName = name,
            PasswordSalt = salt,
            PasswordHash = HashPassword(password, salt)
        };
    }

    private static AccountSession SaveAccount(AutoDbContext db, Account account)
    {
        if (db.Accounts.Any(item => item.Email == account.Email))
            throw new InvalidOperationException("Selle e-posti aadressiga konto on juba olemas.");
        db.Accounts.Add(account);
        db.SaveChanges();
        return Session(account);
    }

    private static byte[] HashPassword(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, PasswordIterations, HashAlgorithmName.SHA256, 32);

    private static AccountSession Session(Account account) => new(account.Id, account.DisplayName, account.IsAdministrator);
}
