namespace Auto67.Models;

public sealed class Account
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public byte[] PasswordSalt { get; set; } = [];
    public byte[] PasswordHash { get; set; } = [];
    public bool IsAdministrator { get; set; }
    public int? OwnerId { get; set; }
    public Owner? Owner { get; set; }
}
