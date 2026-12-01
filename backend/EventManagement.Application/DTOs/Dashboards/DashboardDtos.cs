using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Events;

namespace EventManagement.Application.DTOs.Dashboards;

public class RoleCountDto
{
    public string Role { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int TotalEvents { get; set; }
    public int TotalBookings { get; set; }
    public int UpcomingEvents { get; set; }
    public int CancelledEvents { get; set; }
    public int PublishedEvents { get; set; }
    public int DraftEvents { get; set; }
    public int CompletedEvents { get; set; }
    public IReadOnlyList<RoleCountDto> RoleDistribution { get; set; } = Array.Empty<RoleCountDto>();
}

public class OrganiserDashboardDto
{
    public int TotalEventsCreated { get; set; }
    public int UpcomingEvents { get; set; }
    public int ParticipantRegistrations { get; set; }
    public int AvailableSeats { get; set; }
    public int WaitlistedParticipants { get; set; }
    public IReadOnlyList<EventDto> EventStats { get; set; } = Array.Empty<EventDto>();
}

public class ParticipantDashboardDto
{
    public int UpcomingRegisteredCount { get; set; }
    public int TotalBookingsCount { get; set; }
    public int WaitlistedCount { get; set; }
    public int CancelledCount { get; set; }
    public int UnreadNotificationsCount { get; set; }
    public IReadOnlyList<BookingDto> RecentBookings { get; set; } = Array.Empty<BookingDto>();
}
