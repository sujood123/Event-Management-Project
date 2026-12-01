using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Categories;
using EventManagement.Application.DTOs.Events;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using EventManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests.Services;

public class EventServiceTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"EventTests_{Guid.NewGuid()}")
            .Options;

        return new ApplicationDbContext(options);
    }

    private static async Task<(ApplicationUser Organiser, ApplicationUser OtherOrganiser, EventCategory Category)> SeedBaseAsync(
        ApplicationDbContext db)
    {
        var organiser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = "Meera Krishnan",
            Email = "meera@xyzevents.com",
            UserName = "meera@xyzevents.com"
        };

        var otherOrganiser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FullName = "Arjun Rao",
            Email = "arjun@xyzevents.com",
            UserName = "arjun@xyzevents.com"
        };

        var category = new EventCategory
        {
            Id = Guid.NewGuid(),
            Name = "Workshop",
            Description = "Hands-on workshops",
            IsActive = true
        };

        db.Users.AddRange(organiser, otherOrganiser);
        db.EventCategories.Add(category);
        await db.SaveChangesAsync();

        return (organiser, otherOrganiser, category);
    }

    [Fact]
    public async Task CreateAndPublishEvent_ShouldTransitionFromDraftToPublished()
    {
        await using var db = CreateDbContext();
        var (organiser, _, category) = await SeedBaseAsync(db);
        var service = new EventService(db);

        var eventDate = DateTime.UtcNow.Date.AddDays(14);
        var created = await service.CreateEventAsync(new CreateEventDto
        {
            Title = "React + TypeScript Bootcamp",
            Description = "Full-day practical workshop.",
            CategoryId = category.Id,
            EventDate = eventDate,
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(16, 0, 0),
            Venue = "Lab 2",
            MaxCapacity = 40,
            RegistrationDeadline = eventDate.AddDays(-2),
            PublishImmediately = false
        }, organiser.Id);

        Assert.Equal(EventStatus.Draft, created.Status);
        Assert.Equal("Meera Krishnan", created.OrganiserName);
        Assert.Equal("Workshop", created.CategoryName);

        var published = await service.PublishEventAsync(created.Id, organiser.Id, isAdmin: false);
        Assert.Equal(EventStatus.Published, published.Status);
        Assert.True(published.IsRegistrationOpen);
    }

    [Fact]
    public async Task UpdateEvent_ShouldThrowForbidden_WhenDifferentOrganiserEdits()
    {
        await using var db = CreateDbContext();
        var (organiser, otherOrganiser, category) = await SeedBaseAsync(db);
        var service = new EventService(db);

        var eventDate = DateTime.UtcNow.Date.AddDays(10);
        var created = await service.CreateEventAsync(new CreateEventDto
        {
            Title = "Cloud Architecture Talk",
            Description = "Azure & Kubernetes.",
            CategoryId = category.Id,
            EventDate = eventDate,
            StartTime = new TimeSpan(11, 0, 0),
            EndTime = new TimeSpan(13, 0, 0),
            Venue = "Hall B",
            MaxCapacity = 80,
            RegistrationDeadline = eventDate.AddDays(-1)
        }, organiser.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.UpdateEventAsync(created.Id, new UpdateEventDto
            {
                Title = "Hijacked Title",
                Description = "Updated",
                CategoryId = category.Id,
                EventDate = eventDate,
                StartTime = new TimeSpan(11, 0, 0),
                EndTime = new TimeSpan(13, 0, 0),
                Venue = "Hall B",
                MaxCapacity = 80,
                RegistrationDeadline = eventDate.AddDays(-1)
            }, otherOrganiser.Id, isAdmin: false));
    }

    [Fact]
    public async Task UpdateEvent_ShouldThrowBadRequest_WhenCapacityReducedBelowCurrentRegistrations()
    {
        await using var db = CreateDbContext();
        var (organiser, _, category) = await SeedBaseAsync(db);
        var service = new EventService(db);

        var eventDate = DateTime.UtcNow.Date.AddDays(7);
        var created = await service.CreateEventAsync(new CreateEventDto
        {
            Title = "Security Workshop",
            Description = "OWASP Top 10.",
            CategoryId = category.Id,
            EventDate = eventDate,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Venue = "Room 4",
            MaxCapacity = 30,
            RegistrationDeadline = eventDate.AddDays(-1),
            PublishImmediately = true
        }, organiser.Id);

        var entity = await db.Events.FindAsync(created.Id);
        entity!.CurrentRegistrationCount = 20;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.UpdateEventAsync(created.Id, new UpdateEventDto
            {
                Title = "Security Workshop",
                Description = "OWASP Top 10.",
                CategoryId = category.Id,
                EventDate = eventDate,
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(12, 0, 0),
                Venue = "Room 4",
                MaxCapacity = 15,
                RegistrationDeadline = eventDate.AddDays(-1)
            }, organiser.Id, isAdmin: false));
    }

    [Fact]
    public async Task CancelEvent_ShouldCancelActiveBookingsAndCreateNotifications()
    {
        await using var db = CreateDbContext();
        var (organiser, participant, category) = await SeedBaseAsync(db);
        var service = new EventService(db);

        var eventDate = DateTime.UtcNow.Date.AddDays(8);
        var created = await service.CreateEventAsync(new CreateEventDto
        {
            Title = "AI Hackathon",
            Description = "24-hour innovation challenge.",
            CategoryId = category.Id,
            EventDate = eventDate,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(18, 0, 0),
            Venue = "Innovation Hub",
            MaxCapacity = 50,
            RegistrationDeadline = eventDate.AddDays(-1),
            PublishImmediately = true
        }, organiser.Id);

        var ev = await db.Events.FindAsync(created.Id);
        ev!.CurrentRegistrationCount = 1;
        db.Bookings.Add(new Booking
        {
            EventId = created.Id,
            UserId = participant.Id,
            BookingReference = "EVT-2026-TEST01",
            Status = BookingStatus.Confirmed
        });
        await db.SaveChangesAsync();

        var cancelled = await service.CancelEventAsync(created.Id, "Venue maintenance", organiser.Id, isAdmin: false);

        Assert.Equal(EventStatus.Cancelled, cancelled.Status);
        Assert.Equal(0, cancelled.CurrentRegistrationCount);

        var booking = await db.Bookings.SingleAsync(b => b.EventId == created.Id);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);

        var notification = await db.Notifications.SingleAsync(n => n.UserId == participant.Id);
        Assert.Equal(NotificationType.EventCancelled, notification.Type);
        Assert.Contains("Venue maintenance", notification.Message);
    }

    [Fact]
    public async Task GetEvents_ShouldHideDraftEventsFromParticipants_AndSupportSearchAndSort()
    {
        await using var db = CreateDbContext();
        var (organiser, _, category) = await SeedBaseAsync(db);
        var service = new EventService(db);

        var d1 = DateTime.UtcNow.Date.AddDays(20);
        var d2 = DateTime.UtcNow.Date.AddDays(5);

        await service.CreateEventAsync(new CreateEventDto
        {
            Title = "Draft Secret Summit",
            Description = "Internal draft.",
            CategoryId = category.Id,
            EventDate = d1,
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Venue = "Room 1",
            MaxCapacity = 20,
            RegistrationDeadline = d1.AddDays(-1),
            PublishImmediately = false
        }, organiser.Id);

        await service.CreateEventAsync(new CreateEventDto
        {
            Title = "Kubernetes Deep Dive",
            Description = "Production clusters.",
            CategoryId = category.Id,
            EventDate = d2,
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Venue = "Room 2",
            MaxCapacity = 60,
            RegistrationDeadline = d2.AddDays(-1),
            PublishImmediately = true
        }, organiser.Id);

        var participantView = await service.GetEventsAsync(
            new EventFilterQueryDto { Search = "" },
            currentUserId: null,
            isAdmin: false,
            isOrganiser: false);

        Assert.Equal(1, participantView.TotalCount);
        Assert.Equal("Kubernetes Deep Dive", participantView.Items[0].Title);

        var organiserView = await service.GetEventsAsync(
            new EventFilterQueryDto { MyEventsOnly = true },
            currentUserId: organiser.Id,
            isAdmin: false,
            isOrganiser: true);

        Assert.Equal(2, organiserView.TotalCount);
        Assert.Equal("Kubernetes Deep Dive", organiserView.Items[0].Title); // earliest date first
    }

    [Fact]
    public async Task CategoryService_ShouldRejectDuplicateNames_AndBlockDeletingInUseCategory()
    {
        await using var db = CreateDbContext();
        var (organiser, _, category) = await SeedBaseAsync(db);
        var catService = new EventCategoryService(db);
        var eventService = new EventService(db);

        await Assert.ThrowsAsync<ConflictException>(() =>
            catService.CreateCategoryAsync(new CreateEventCategoryDto { Name = "Workshop" }));

        var eventDate = DateTime.UtcNow.Date.AddDays(6);
        await eventService.CreateEventAsync(new CreateEventDto
        {
            Title = "Category Bound Event",
            Description = "Uses Workshop category.",
            CategoryId = category.Id,
            EventDate = eventDate,
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Venue = "Main Hall",
            MaxCapacity = 20,
            RegistrationDeadline = eventDate.AddDays(-1)
        }, organiser.Id);

        await Assert.ThrowsAsync<ConflictException>(() => catService.DeleteCategoryAsync(category.Id));
    }
}
