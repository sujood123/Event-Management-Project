using EventManagement.Application.Common.Exceptions;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using EventManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests.Services;

public class BookingServiceTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"BookingTests_{Guid.NewGuid()}")
            .Options;

        return new ApplicationDbContext(options);
    }

    private static async Task<(ApplicationUser Organiser, ApplicationUser User1, ApplicationUser User2, ApplicationUser User3, Event PublishedEvent)> SeedEventAsync(
        ApplicationDbContext db,
        int maxCapacity = 1,
        EventStatus status = EventStatus.Published,
        DateTime? deadlineOverride = null)
    {
        var organiser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = "Organiser Lead",
            Email = "organiser@xyzevents.com",
            UserName = "organiser@xyzevents.com"
        };
        var u1 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "User One", Email = "u1@xyzevents.com", UserName = "u1@xyzevents.com" };
        var u2 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "User Two", Email = "u2@xyzevents.com", UserName = "u2@xyzevents.com" };
        var u3 = new ApplicationUser { Id = Guid.NewGuid(), FullName = "User Three", Email = "u3@xyzevents.com", UserName = "u3@xyzevents.com" };

        var category = new EventCategory
        {
            Id = Guid.NewGuid(),
            Name = "Workshop",
            IsActive = true
        };

        var eventDate = DateTime.UtcNow.Date.AddDays(5);
        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Title = "Microservices with .NET 8",
            Description = "Hands-on lab.",
            CategoryId = category.Id,
            EventDate = eventDate,
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(16, 0, 0),
            Venue = "Lab 1",
            OrganiserId = organiser.Id,
            MaxCapacity = maxCapacity,
            CurrentRegistrationCount = 0,
            RegistrationDeadline = deadlineOverride ?? eventDate.AddDays(-1),
            Status = status
        };

        db.Users.AddRange(organiser, u1, u2, u3);
        db.EventCategories.Add(category);
        db.Events.Add(ev);
        await db.SaveChangesAsync();

        return (organiser, u1, u2, u3, ev);
    }

    [Fact]
    public async Task CreateBooking_ShouldConfirmSeatAndIncrementCount_WhenCapacityAvailable()
    {
        await using var db = CreateDbContext();
        var (_, u1, _, _, ev) = await SeedEventAsync(db, maxCapacity: 2);
        var service = new BookingService(db);

        var booking = await service.CreateBookingAsync(ev.Id, u1.Id);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Null(booking.WaitlistPosition);
        Assert.StartsWith("EVT-", booking.BookingReference);

        var updatedEvent = await db.Events.FindAsync(ev.Id);
        Assert.Equal(1, updatedEvent!.CurrentRegistrationCount);

        var notification = await db.Notifications.SingleAsync(n => n.UserId == u1.Id);
        Assert.Equal(NotificationType.BookingConfirmed, notification.Type);
    }

    [Fact]
    public async Task CreateBooking_ShouldPreventDuplicateRegistration()
    {
        await using var db = CreateDbContext();
        var (_, u1, _, _, ev) = await SeedEventAsync(db, maxCapacity: 5);
        var service = new BookingService(db);

        await service.CreateBookingAsync(ev.Id, u1.Id);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateBookingAsync(ev.Id, u1.Id));
    }

    [Fact]
    public async Task CreateBooking_ShouldPlaceOnWaitlist_WhenEventIsFull_AndNeverExceedMaxCapacity()
    {
        await using var db = CreateDbContext();
        var (_, u1, u2, u3, ev) = await SeedEventAsync(db, maxCapacity: 1);
        var service = new BookingService(db);

        var b1 = await service.CreateBookingAsync(ev.Id, u1.Id);
        var b2 = await service.CreateBookingAsync(ev.Id, u2.Id);
        var b3 = await service.CreateBookingAsync(ev.Id, u3.Id);

        Assert.Equal(BookingStatus.Confirmed, b1.Status);
        Assert.Equal(BookingStatus.Waitlisted, b2.Status);
        Assert.Equal(1, b2.WaitlistPosition);
        Assert.Equal(BookingStatus.Waitlisted, b3.Status);
        Assert.Equal(2, b3.WaitlistPosition);

        var updatedEvent = await db.Events.FindAsync(ev.Id);
        Assert.Equal(1, updatedEvent!.CurrentRegistrationCount);
    }

    [Fact]
    public async Task CancelConfirmedBooking_ShouldAutomaticallyPromoteFirstWaitlistedParticipant()
    {
        await using var db = CreateDbContext();
        var (_, u1, u2, u3, ev) = await SeedEventAsync(db, maxCapacity: 1);
        var service = new BookingService(db);

        var b1 = await service.CreateBookingAsync(ev.Id, u1.Id);
        var b2 = await service.CreateBookingAsync(ev.Id, u2.Id);
        var b3 = await service.CreateBookingAsync(ev.Id, u3.Id);

        var cancelled = await service.CancelBookingAsync(b1.Id, u1.Id, isAdmin: false, isOrganiser: false);
        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);

        var promotedB2 = await db.Bookings.FindAsync(b2.Id);
        Assert.Equal(BookingStatus.Confirmed, promotedB2!.Status);
        Assert.Null(promotedB2.WaitlistPosition);
        Assert.NotNull(promotedB2.PromotedAt);

        var shiftedB3 = await db.Bookings.FindAsync(b3.Id);
        Assert.Equal(BookingStatus.Waitlisted, shiftedB3!.Status);
        Assert.Equal(1, shiftedB3.WaitlistPosition);

        var updatedEvent = await db.Events.FindAsync(ev.Id);
        Assert.Equal(1, updatedEvent!.CurrentRegistrationCount);

        var promoNotification = await db.Notifications
            .Where(n => n.UserId == u2.Id && n.Type == NotificationType.WaitlistPromoted)
            .SingleOrDefaultAsync();
        Assert.NotNull(promoNotification);
    }

    [Fact]
    public async Task CancelConfirmedBooking_ShouldDecrementCount_WhenWaitlistEmpty()
    {
        await using var db = CreateDbContext();
        var (_, u1, _, _, ev) = await SeedEventAsync(db, maxCapacity: 2);
        var service = new BookingService(db);

        var b1 = await service.CreateBookingAsync(ev.Id, u1.Id);
        await service.CancelBookingAsync(b1.Id, u1.Id, isAdmin: false, isOrganiser: false);

        var updatedEvent = await db.Events.FindAsync(ev.Id);
        Assert.Equal(0, updatedEvent!.CurrentRegistrationCount);

        // User can re-register cleanly after cancelling
        var rebooked = await service.CreateBookingAsync(ev.Id, u1.Id);
        Assert.Equal(BookingStatus.Confirmed, rebooked.Status);
    }

    [Fact]
    public async Task CancelBooking_ShouldThrowForbidden_WhenUnrelatedUserCancels()
    {
        await using var db = CreateDbContext();
        var (_, u1, u2, _, ev) = await SeedEventAsync(db, maxCapacity: 2);
        var service = new BookingService(db);

        var b1 = await service.CreateBookingAsync(ev.Id, u1.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.CancelBookingAsync(b1.Id, u2.Id, isAdmin: false, isOrganiser: false));
    }

    [Fact]
    public async Task CreateBooking_ShouldRejectDraftOrExpiredEvents()
    {
        await using var db = CreateDbContext();
        var (_, u1, _, _, draftEvent) = await SeedEventAsync(db, status: EventStatus.Draft);
        var service = new BookingService(db);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateBookingAsync(draftEvent.Id, u1.Id));

        var (_, u2, _, _, expiredEvent) = await SeedEventAsync(
            db,
            status: EventStatus.Published,
            deadlineOverride: DateTime.UtcNow.AddHours(-2));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateBookingAsync(expiredEvent.Id, u2.Id));
    }
}
