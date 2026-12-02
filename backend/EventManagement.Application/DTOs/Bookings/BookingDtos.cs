using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Bookings;

public class CreateBookingDto
{
    public Guid EventId { get; set; }
}

public class BookingDto
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Venue { get; set; } = string.Empty;
    public decimal EventPrice { get; set; }
    public EventStatus EventStatus { get; set; }

    public Guid UserId { get; set; }
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string? ParticipantDepartment { get; set; }

    public string BookingReference { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public int? WaitlistPosition { get; set; }
    public AttendanceStatus AttendanceStatus { get; set; }
    public string AttendanceStatusName => AttendanceStatus.ToString();

    public DateTime BookedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? PromotedAt { get; set; }
}

public class BookingFilterQueryDto
{
    public Guid? EventId { get; set; }
    public BookingStatus? Status { get; set; }
    public string? Search { get; set; }
    public string? Timeframe { get; set; } // "upcoming", "past", "all"
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
