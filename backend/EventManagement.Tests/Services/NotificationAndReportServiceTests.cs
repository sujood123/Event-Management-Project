using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Notifications;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using EventManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests.Services;

public class NotificationAndReportServiceTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Phase6Tests_{Guid.NewGuid()}")
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task NotificationService_ShouldTrackUnreadAndEnforceOwnership()
    {
        await using var db = CreateDbContext();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();

        var n1 = new Notification
        {
            UserId = user1,
            Title = "Booking Confirmed",
            Message = "Seat confirmed.",
            Type = NotificationType.BookingConfirmed
        };
        var n2 = new Notification
        {
            UserId = user1,
            Title = "Reminder",
            Message = "Starts tomorrow.",
            Type = NotificationType.EventReminder
        };
        db.Notifications.AddRange(n1, n2);
        await db.SaveChangesAsync();

        var service = new NotificationService(db);

        Assert.Equal(2, await service.GetUnreadCountAsync(user1));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.MarkAsReadAsync(n1.Id, user2));

        var read = await service.MarkAsReadAsync(n1.Id, user1);
        Assert.True(read.IsRead);
        Assert.Equal(1, await service.GetUnreadCountAsync(user1));

        var markedAll = await service.MarkAllAsReadAsync(user1);
        Assert.Equal(1, markedAll);
        Assert.Equal(0, await service.GetUnreadCountAsync(user1));
    }

    [Fact]
    public async Task SendEventReminders_ShouldNotifyOnlyConfirmedParticipants()
    {
        await using var db = CreateDbContext();
        var organiser = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Org", Email = "org@test.com", UserName = "org@test.com" };
        var confirmedUser = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Confirmed", Email = "c@test.com", UserName = "c@test.com" };
        var waitlistedUser = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Waitlisted", Email = "w@test.com", UserName = "w@test.com" };
        var category = new EventCategory { Id = Guid.NewGuid(), Name = "Webinar", IsActive = true };

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Azure AI Webinar",
            Description = "Live session",
            CategoryId = category.Id,
            EventDate = DateTime.UtcNow.Date.AddDays(3),
            StartTime = new TimeSpan(14, 0, 0),
            EndTime = new TimeSpan(16, 0, 0),
            Venue = "Teams",
            OrganiserId = organiser.Id,
            MaxCapacity = 1,
            CurrentRegistrationCount = 1,
            RegistrationDeadline = DateTime.UtcNow.AddDays(2),
            Status = EventStatus.Published
        };

        db.Users.AddRange(organiser, confirmedUser, waitlistedUser);
        db.EventCategories.Add(category);
        db.Events.Add(ev);
        db.Bookings.AddRange(
            new Booking
            {
                EventId = ev.Id,
                UserId = confirmedUser.Id,
                BookingReference = "EVT-2026-C01",
                Status = BookingStatus.Confirmed
            },
            new Booking
            {
                EventId = ev.Id,
                UserId = waitlistedUser.Id,
                BookingReference = "EVT-2026-W01",
                Status = BookingStatus.Waitlisted,
                WaitlistPosition = 1
            });
        await db.SaveChangesAsync();

        var service = new NotificationService(db);
        var result = await service.SendEventRemindersAsync(ev.Id, organiser.Id, isAdmin: false);

        Assert.Equal(1, result.NotificationsSent);
        var reminders = await db.Notifications.Where(n => n.Type == NotificationType.EventReminder).ToListAsync();
        Assert.Single(reminders);
        Assert.Equal(confirmedUser.Id, reminders[0].UserId);
    }

    [Fact]
    public async Task AttendanceAndReports_ShouldCalculateUtilisationAndAttendanceAccurately()
    {
        await using var db = CreateDbContext();
        var organiser = new ApplicationUser { Id = Guid.NewGuid(), FullName = "Org", Email = "org@test.com", UserName = "org@test.com" };
        var u1 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "P1", Email = "p1@test.com", UserName = "p1@test.com", Department = "Eng" };
        var u2 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "P2", Email = "p2@test.com", UserName = "p2@test.com", Department = "QA" };
        var u3 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "P3", Email = "p3@test.com", UserName = "p3@test.com" };
        var category = new EventCategory { Id = Guid.NewGuid(), Name = "Training", IsActive = true };

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Security Training",
            Description = "Annual compliance",
            CategoryId = category.Id,
            EventDate = DateTime.UtcNow.Date.AddDays(4),
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Venue = "Room 10",
            OrganiserId = organiser.Id,
            MaxCapacity = 4,
            CurrentRegistrationCount = 2,
            RegistrationDeadline = DateTime.UtcNow.AddDays(2),
            Status = EventStatus.Published
        };

        var b1 = new Booking { EventId = ev.Id, UserId = u1.Id, BookingReference = "EVT-2026-A1", Status = BookingStatus.Confirmed };
        var b2 = new Booking { EventId = ev.Id, UserId = u2.Id, BookingReference = "EVT-2026-A2", Status = BookingStatus.Confirmed };
        var b3 = new Booking { EventId = ev.Id, UserId = u3.Id, BookingReference = "EVT-2026-A3", Status = BookingStatus.Cancelled };

        db.Users.AddRange(organiser, u1, u2, u3);
        db.EventCategories.Add(category);
        db.Events.Add(ev);
        db.Bookings.AddRange(b1, b2, b3);
        await db.SaveChangesAsync();

        var service = new ReportAndAttendanceService(db);

        // Cannot mark attendance on cancelled booking
        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateAttendanceAsync(b3.Id, AttendanceStatus.Present, organiser.Id, isAdmin: false));

        await service.UpdateAttendanceAsync(b1.Id, AttendanceStatus.Present, organiser.Id, isAdmin: false);
        await service.UpdateAttendanceAsync(b2.Id, AttendanceStatus.Absent, organiser.Id, isAdmin: false);

        var overview = await service.GetReportsOverviewAsync(organiser.Id, isAdmin: false);
        Assert.Equal(1, overview.TotalEvents);
        Assert.Equal(2, overview.TotalConfirmedBookings);
        Assert.Equal(1, overview.TotalCancelledBookings);
        Assert.Equal(1, overview.TotalPresent);
        Assert.Equal(1, overview.TotalAbsent);
        Assert.Equal(50.0, overview.OverallCapacityUtilisationPercent);

        var roster = await service.GetEventParticipantsReportAsync(ev.Id, organiser.Id, isAdmin: false);
        Assert.Equal(3, roster.Count);
    }

    [Fact]
    public async Task DashboardService_ShouldReturnAdminOrganiserAndParticipantStats()
    {
        await using var db = CreateDbContext();
        var roleId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var partId = Guid.NewGuid();

        db.Roles.Add(new IdentityRole<Guid> { Id = roleId, Name = Roles.Participant, NormalizedName = "PARTICIPANT" });
        db.Users.AddRange(
            new ApplicationUser { Id = adminId, FullName = "Admin", Email = "a@t.com", UserName = "a@t.com" },
            new ApplicationUser { Id = orgId, FullName = "Org", Email = "o@t.com", UserName = "o@t.com" },
            new ApplicationUser { Id = partId, FullName = "Part", Email = "p@t.com", UserName = "p@t.com" });
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = partId, RoleId = roleId });

        var cat = new EventCategory { Id = Guid.NewGuid(), Name = "Hackathon", IsActive = true };
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Internal Hackathon",
            Description = "Build fast",
            CategoryId = cat.Id,
            EventDate = DateTime.UtcNow.Date.AddDays(5),
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            Venue = "Main Hall",
            OrganiserId = orgId,
            MaxCapacity = 10,
            CurrentRegistrationCount = 1,
            RegistrationDeadline = DateTime.UtcNow.AddDays(3),
            Status = EventStatus.Published
        };
        db.EventCategories.Add(cat);
        db.Events.Add(ev);
        db.Bookings.Add(new Booking
        {
            EventId = ev.Id,
            UserId = partId,
            BookingReference = "EVT-2026-D1",
            Status = BookingStatus.Confirmed
        });
        db.Notifications.Add(new Notification
        {
            UserId = partId,
            EventId = ev.Id,
            Title = "Confirmed",
            Message = "Confirmed",
            Type = NotificationType.BookingConfirmed
        });
        await db.SaveChangesAsync();

        var eventService = new EventService(db);
        var bookingService = new BookingService(db);
        var dashboardService = new DashboardService(db, eventService, bookingService);

        var adminStats = await dashboardService.GetAdminDashboardAsync();
        Assert.Equal(3, adminStats.TotalUsers);
        Assert.Equal(1, adminStats.TotalEvents);
        Assert.Equal(1, adminStats.TotalBookings);

        var orgStats = await dashboardService.GetOrganiserDashboardAsync(orgId);
        Assert.Equal(1, orgStats.TotalEventsCreated);
        Assert.Equal(1, orgStats.ParticipantRegistrations);
        Assert.Equal(9, orgStats.AvailableSeats);

        var partStats = await dashboardService.GetParticipantDashboardAsync(partId);
        Assert.Equal(1, partStats.UpcomingRegisteredCount);
        Assert.Equal(1, partStats.UnreadNotificationsCount);
    }
}
