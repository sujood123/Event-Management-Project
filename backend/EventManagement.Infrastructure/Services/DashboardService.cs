using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Dashboards;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using AppRoles = EventManagement.Domain.Constants.Roles;

namespace EventManagement.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IEventService _eventService;
    private readonly IBookingService _bookingService;

    public DashboardService(
        ApplicationDbContext dbContext,
        IEventService eventService,
        IBookingService bookingService)
    {
        _dbContext = dbContext;
        _eventService = eventService;
        _bookingService = bookingService;
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;

        var totalUsers = await _dbContext.Users.AsNoTracking().CountAsync(cancellationToken);
        var totalBookings = await _dbContext.Bookings.AsNoTracking().CountAsync(cancellationToken);

        var events = await _dbContext.Events
            .AsNoTracking()
            .Select(e => new { e.Status, e.EventDate })
            .ToListAsync(cancellationToken);

        var roleRows = await (
            from ur in _dbContext.UserRoles.AsNoTracking()
            join r in _dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            group ur by r.Name into g
            select new { Role = g.Key!, Count = g.Count() }
        ).ToListAsync(cancellationToken);

        var roleDistribution = AppRoles.All
            .Select(roleName => new RoleCountDto
            {
                Role = roleName,
                Count = roleRows.FirstOrDefault(r => r.Role == roleName)?.Count ?? 0
            })
            .ToList();

        return new AdminDashboardDto
        {
            TotalUsers = totalUsers,
            TotalEvents = events.Count,
            TotalBookings = totalBookings,
            UpcomingEvents = events.Count(e =>
                e.EventDate.Date >= today &&
                e.Status != EventStatus.Cancelled &&
                e.Status != EventStatus.Completed),
            CancelledEvents = events.Count(e => e.Status == EventStatus.Cancelled),
            PublishedEvents = events.Count(e => e.Status == EventStatus.Published),
            DraftEvents = events.Count(e => e.Status == EventStatus.Draft),
            CompletedEvents = events.Count(e => e.Status == EventStatus.Completed),
            RoleDistribution = roleDistribution
        };
    }

    public async Task<OrganiserDashboardDto> GetOrganiserDashboardAsync(
        Guid organiserId,
        CancellationToken cancellationToken = default)
    {
        var eventsResult = await _eventService.GetEventsAsync(
            new EventFilterQueryDto
            {
                MyEventsOnly = true,
                Timeframe = "all",
                PageNumber = 1,
                PageSize = 50
            },
            organiserId,
            isAdmin: false,
            isOrganiser: true,
            cancellationToken);

        var today = DateTime.UtcNow.Date;
        var items = eventsResult.Items;

        return new OrganiserDashboardDto
        {
            TotalEventsCreated = eventsResult.TotalCount,
            UpcomingEvents = items.Count(e =>
                e.EventDate.Date >= today &&
                e.Status != EventStatus.Cancelled &&
                e.Status != EventStatus.Completed),
            ParticipantRegistrations = items.Sum(e => e.CurrentRegistrationCount),
            AvailableSeats = items
                .Where(e => e.Status == EventStatus.Published)
                .Sum(e => e.AvailableSeats),
            WaitlistedParticipants = items.Sum(e => e.WaitlistCount),
            EventStats = items.Take(10).ToList()
        };
    }

    public async Task<ParticipantDashboardDto> GetParticipantDashboardAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;

        var bookingsResult = await _bookingService.GetMyBookingsAsync(
            userId,
            new BookingFilterQueryDto { PageNumber = 1, PageSize = 50 },
            cancellationToken);

        var unreadCount = await _dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

        var items = bookingsResult.Items;

        return new ParticipantDashboardDto
        {
            UpcomingRegisteredCount = items.Count(b =>
                b.Status == BookingStatus.Confirmed && b.EventDate.Date >= today),
            TotalBookingsCount = bookingsResult.TotalCount,
            WaitlistedCount = items.Count(b => b.Status == BookingStatus.Waitlisted),
            CancelledCount = items.Count(b => b.Status == BookingStatus.Cancelled),
            UnreadNotificationsCount = unreadCount,
            RecentBookings = items.Take(5).ToList()
        };
    }
}
