using System.ComponentModel.DataAnnotations;

namespace Auto67.Models;

public enum BookingStatus { Ootel, Kinnitatud, TagasiLukatud }

public sealed class Booking
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    [MaxLength(120)] public string ServiceName { get; set; } = "";
    public decimal Price { get; set; }
    [MaxLength(20)] public string RegistrationNumber { get; set; } = "";
    public DateTime RequestedDate { get; set; }
    public BookingStatus Status { get; set; }
}
