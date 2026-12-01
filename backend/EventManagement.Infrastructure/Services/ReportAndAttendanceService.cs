using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class ReportAndAttendanceService : IReportService, IAttendanceService
{
    private readonly ApplicationDbContext _dbContext;

    public ReportAndAttendanceService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReportsOverviewDto> GetReportsOverviewAsync(
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var eventsQuery = _dbContext.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .AsQueryable();

        if (!isAdmin)
        {
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == actingUserId);
        }

        var events = await eventsQuery
            .OrderByDescending(e => e.EventDate)
            .ToListAsync(cancellationToken);

        var eventIds = events.Select(e => e.Id).ToList();

        var bookingAggregates = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => eventIds.Contains(b.EventId))
            .Select(b => new { b.EventId, b.Status, b.AttendanceStatus })
            .ToListAsync(cancellationToken);

        var byEvent = bookingAggregates
            .GroupBy(b => b.EventId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var eventReports = events.Select(ev =>
        {
            var rows = byEvent.GetValueOrDefault(ev.Id) ?? [];
            var confirmed = rows.Count(r => r.Status == BookingStatus.Confirmed);
            var waitlisted = rows.Count(r => r.Status == BookingStatus.Waitlisted);
            var cancelled = rows.Count(r => r.Status == BookingStatus.Cancelled);
            var present = rows.Count(r => r.Status == BookingStatus.Confirmed && r.AttendanceStatus == AttendanceStatus.Present);
            var absent = rows.Count(r => r.Status == BookingStatus.Confirmed && r.AttendanceStatus == AttendanceStatus.Absent);
            var pending = rows.Count(r => r.Status == BookingStatus.Confirmed && r.AttendanceStatus == AttendanceStatus.Pending);
            var utilisation = ev.MaxCapacity > 0
                ? Math.Round((double)confirmed / ev.MaxCapacity * 100, 1)
                : 0;

            return new EventReportItemDto
            {
                EventId = ev.Id,
                Title = ev.Title,
                CategoryName = ev.Category?.Name ?? string.Empty,
                EventDate = ev.EventDate,
                Status = ev.Status,
                MaxCapacity = ev.MaxCapacity,
                ConfirmedCount = confirmed,
                WaitlistedCount = waitlisted,
                CancelledCount = cancelled,
                PresentCount = present,
                AbsentCount = absent,
                PendingAttendanceCount = pending,
                CapacityUtilisationPercent = utilisation
            };
        }).ToList();

        var totalCapacity = eventReports.Sum(r => r.MaxCapacity);
        var totalConfirmed = eventReports.Sum(r => r.ConfirmedCount);

        return new ReportsOverviewDto
        {
            TotalEvents = eventReports.Count,
            TotalConfirmedBookings = totalConfirmed,
            TotalWaitlistedBookings = eventReports.Sum(r => r.WaitlistedCount),
            TotalCancelledBookings = eventReports.Sum(r => r.CancelledCount),
            TotalPresent = eventReports.Sum(r => r.PresentCount),
            TotalAbsent = eventReports.Sum(r => r.AbsentCount),
            OverallCapacityUtilisationPercent = totalCapacity > 0
                ? Math.Round((double)totalConfirmed / totalCapacity * 100, 1)
                : 0,
            EventReports = eventReports
        };
    }

    public async Task<IReadOnlyList<ParticipantReportRowDto>> GetEventParticipantsReportAsync(
        Guid eventId,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await _dbContext.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
            ?? throw new NotFoundException($"Event '{eventId}' was not found.");

        if (!isAdmin && ev.OrganiserId != actingUserId)
        {
            throw new ForbiddenException("You can only view participant reports for events you organise.");
        }

        var bookings = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.EventId == eventId)
            .OrderBy(b => b.Status)
            .ThenBy(b => b.WaitlistPosition ?? int.MaxValue)
            .ThenBy(b => b.BookedAt)
            .ToListAsync(cancellationToken);

        var userIds = bookings.Select(b => b.UserId).Distinct().ToList();
        var users = await _dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.Email, u.Department })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        return bookings.Select(b =>
        {
            users.TryGetValue(b.UserId, out var u);
            return new ParticipantReportRowDto
            {
                BookingId = b.Id,
                BookingReference = b.BookingReference,
                ParticipantName = u?.FullName ?? string.Empty,
                ParticipantEmail = u?.Email ?? string.Empty,
                Department = u?.Department,
                BookingStatus = b.Status,
                WaitlistPosition = b.WaitlistPosition,
                AttendanceStatus = b.AttendanceStatus,
                BookedAt = b.BookedAt
            };
        }).ToList();
    }

    public async Task<BookingDto> UpdateAttendanceAsync(
        Guid bookingId,
        AttendanceStatus attendanceStatus,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var booking = await _dbContext.Bookings
            .Include(b => b.Event)
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
            ?? throw new NotFoundException($"Booking '{bookingId}' was not found.");

        var ev = booking.Event
            ?? throw new NotFoundException("Associated event was not found.");

        if (!isAdmin && ev.OrganiserId != actingUserId)
        {
            throw new ForbiddenException("You can only manage attendance for events you organise.");
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            throw new BadRequestException(
                "Attendance can only be recorded for Confirmed bookings.");
        }

        booking.AttendanceStatus = attendanceStatus;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var user = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == booking.UserId)
            .Select(u => new { u.FullName, u.Email, u.Department })
            .FirstOrDefaultAsync(cancellationToken);

        return new BookingDto
        {
            Id = booking.Id,
            EventId = booking.EventId,
            EventTitle = ev.Title,
            EventDate = ev.EventDate,
            StartTime = ev.StartTime,
            EndTime = ev.EndTime,
            Venue = ev.Venue,
            EventStatus = ev.Status,
            UserId = booking.UserId,
            ParticipantName = user?.FullName ?? string.Empty,
            ParticipantEmail = user?.Email ?? string.Empty,
            ParticipantDepartment = user?.Department,
            BookingReference = booking.BookingReference,
            Status = booking.Status,
            WaitlistPosition = booking.WaitlistPosition,
            AttendanceStatus = booking.AttendanceStatus,
            BookedAt = booking.BookedAt,
            CancelledAt = booking.CancelledAt,
            PromotedAt = booking.PromotedAt
        };
    }
}
