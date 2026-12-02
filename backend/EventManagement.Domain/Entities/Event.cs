using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Event : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public EventCategory? Category { get; set; }

    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Venue { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }

    public Guid OrganiserId { get; set; }

    public int MaxCapacity { get; set; }
    public decimal Price { get; set; }
    public DateTime RegistrationDeadline { get; set; }
    public int CurrentRegistrationCount { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;

    // Optimistic concurrency token mapped to SQL Server rowversion
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
