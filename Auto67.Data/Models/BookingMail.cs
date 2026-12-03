namespace Auto67.Models;

public sealed class BookingMail
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public BookingStatus Status { get; set; }
    public DateTime AvailableUtc { get; set; }
    public Guid? Claim { get; set; }
}
