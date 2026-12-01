using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Reports;

public class EventReportItemDto
{
    public Guid EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public EventStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public int MaxCapacity { get; set; }
    public int ConfirmedCount { get; set; }
    public int WaitlistedCount { get; set; }
    public int CancelledCount { get; set; }
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int PendingAttendanceCount { get; set; }
    public double CapacityUtilisationPercent { get; set; }
}

public class ReportsOverviewDto
{
    public int TotalEvents { get; set; }
    public int TotalConfirmedBookings { get; set; }
    public int TotalWaitlistedBookings { get; set; }
    public int TotalCancelledBookings { get; set; }
    public int TotalPresent { get; set; }
    public int TotalAbsent { get; set; }
    public double OverallCapacityUtilisationPercent { get; set; }
    public IReadOnlyList<EventReportItemDto> EventReports { get; set; } = Array.Empty<EventReportItemDto>();
}

public class ParticipantReportRowDto
{
    public Guid BookingId { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public string ParticipantName { get; set; } = string.Empty;
    public string ParticipantEmail { get; set; } = string.Empty;
    public string? Department { get; set; }
    public BookingStatus BookingStatus { get; set; }
    public string BookingStatusName => BookingStatus.ToString();
    public int? WaitlistPosition { get; set; }
    public AttendanceStatus AttendanceStatus { get; set; }
    public string AttendanceStatusName => AttendanceStatus.ToString();
    public DateTime BookedAt { get; set; }
}

public class UpdateAttendanceDto
{
    public AttendanceStatus AttendanceStatus { get; set; }
}
