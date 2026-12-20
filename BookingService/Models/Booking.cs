namespace BookingService.Models;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string ResourceId { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public int NumberOfTickets { get; set; }

    public DateTime BookingDate { get; set; } = DateTime.UtcNow;

    public BookingStatus Status { get; set; } = BookingStatus.Active;
}

public enum BookingStatus
{
    Active,
    Cancelled
}
