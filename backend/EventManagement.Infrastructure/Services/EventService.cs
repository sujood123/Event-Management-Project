using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class EventService : IEventService
{
    private readonly ApplicationDbContext _dbContext;

    public EventService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<EventDto>> GetEventsAsync(
        EventFilterQueryDto query,
        Guid? currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var today = DateTime.UtcNow.Date;

        var eventsQuery = _dbContext.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .AsQueryable();

        // Enforce role visibility
        if (!isAdmin)
        {
            if (isOrganiser && currentUserId.HasValue)
            {
                eventsQuery = query.MyEventsOnly
                    ? eventsQuery.Where(e => e.OrganiserId == currentUserId.Value)
                    : eventsQuery.Where(e =>
                        e.Status == EventStatus.Published ||
                        e.Status == EventStatus.Completed ||
                        e.OrganiserId == currentUserId.Value);
            }
            else
            {
                eventsQuery = eventsQuery.Where(e =>
                    e.Status == EventStatus.Published ||
                    e.Status == EventStatus.Completed);
            }
        }
        else if (query.MyEventsOnly && currentUserId.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == currentUserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            eventsQuery = eventsQuery.Where(e =>
                e.Title.ToLower().Contains(term) ||
                e.Description.ToLower().Contains(term) ||
                e.Venue.ToLower().Contains(term) ||
                (e.Category != null && e.Category.Name.ToLower().Contains(term)));
        }

        if (query.CategoryId.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.CategoryId == query.CategoryId.Value);
        }

        if (query.Status.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.Status == query.Status.Value);
        }

        if (query.OrganiserId.HasValue)
        {
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == query.OrganiserId.Value);
        }

        if (query.DateFrom.HasValue)
        {
            var fromDate = query.DateFrom.Value.Date;
            eventsQuery = eventsQuery.Where(e => e.EventDate >= fromDate);
        }

        if (query.DateTo.HasValue)
        {
            var toDate = query.DateTo.Value.Date;
            eventsQuery = eventsQuery.Where(e => e.EventDate <= toDate);
        }

        if (query.HasAvailableSeats == true)
        {
            eventsQuery = eventsQuery.Where(e => e.CurrentRegistrationCount < e.MaxCapacity);
        }
        else if (query.HasAvailableSeats == false)
        {
            eventsQuery = eventsQuery.Where(e => e.CurrentRegistrationCount >= e.MaxCapacity);
        }

        switch (query.Timeframe?.ToLowerInvariant())
        {
            case "upcoming":
                eventsQuery = eventsQuery.Where(e =>
                    e.EventDate >= today &&
                    e.Status != EventStatus.Completed &&
                    e.Status != EventStatus.Cancelled);
                break;
            case "completed":
                eventsQuery = eventsQuery.Where(e =>
                    e.Status == EventStatus.Completed ||
                    (e.EventDate < today && e.Status == EventStatus.Published));
                break;
        }

        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        eventsQuery = query.SortBy?.ToLowerInvariant() switch
        {
            "title" => descending ? eventsQuery.OrderByDescending(e => e.Title) : eventsQuery.OrderBy(e => e.Title),
            "capacity" => descending ? eventsQuery.OrderByDescending(e => e.MaxCapacity) : eventsQuery.OrderBy(e => e.MaxCapacity),
            "registrations" => descending ? eventsQuery.OrderByDescending(e => e.CurrentRegistrationCount) : eventsQuery.OrderBy(e => e.CurrentRegistrationCount),
            "createdat" => descending ? eventsQuery.OrderByDescending(e => e.CreatedAt) : eventsQuery.OrderBy(e => e.CreatedAt),
            _ => descending
                ? eventsQuery.OrderByDescending(e => e.EventDate).ThenByDescending(e => e.StartTime)
                : eventsQuery.OrderBy(e => e.EventDate).ThenBy(e => e.StartTime)
        };

        var totalCount = await eventsQuery.CountAsync(cancellationToken);

        var pagedEvents = await eventsQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = await MapEventsToDtosAsync(pagedEvents, cancellationToken);

        return new PagedResult<EventDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<EventDto> GetEventByIdAsync(
        Guid id,
        Guid? currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default)
    {
        var ev = await _dbContext.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Event '{id}' was not found.");

        var isPublicStatus = ev.Status == EventStatus.Published || ev.Status == EventStatus.Completed;
        var isOwner = currentUserId.HasValue && ev.OrganiserId == currentUserId.Value;

        if (!isPublicStatus && !isAdmin && !(isOrganiser && isOwner))
        {
            throw new ForbiddenException("You do not have permission to view this event.");
        }

        var mapped = await MapEventsToDtosAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> CreateEventAsync(
        CreateEventDto request,
        Guid organiserId,
        CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.EventCategories
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Event category '{request.CategoryId}' was not found.");

        if (!category.IsActive)
        {
            throw new BadRequestException($"Category '{category.Name}' is inactive and cannot be used for new events.");
        }

        var ev = new Event
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CategoryId = request.CategoryId,
            EventDate = request.EventDate.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Venue = request.Venue.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            OrganiserId = organiserId,
            MaxCapacity = request.MaxCapacity,
            Price = request.Price,
            RegistrationDeadline = request.RegistrationDeadline,
            CurrentRegistrationCount = 0,
            Status = request.PublishImmediately ? EventStatus.Published : EventStatus.Draft
        };

        _dbContext.Events.Add(ev);
        await _dbContext.SaveChangesAsync(cancellationToken);

        ev.Category = category;
        var mapped = await MapEventsToDtosAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> UpdateEventAsync(
        Guid id,
        UpdateEventDto request,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await GetOwnedEventAsync(id, actingUserId, isAdmin, cancellationToken);

        if (ev.Status == EventStatus.Cancelled || ev.Status == EventStatus.Completed)
        {
            throw new BadRequestException($"Cannot edit an event that is already {ev.Status}.");
        }

        if (request.MaxCapacity < ev.CurrentRegistrationCount)
        {
            throw new BadRequestException(
                $"Maximum capacity ({request.MaxCapacity}) cannot be less than current confirmed registrations ({ev.CurrentRegistrationCount}).");
        }

        var category = await _dbContext.EventCategories
            .FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Event category '{request.CategoryId}' was not found.");

        if (!category.IsActive && ev.CategoryId != request.CategoryId)
        {
            throw new BadRequestException($"Category '{category.Name}' is inactive.");
        }

        ev.Title = request.Title.Trim();
        ev.Description = request.Description.Trim();
        ev.CategoryId = request.CategoryId;
        ev.EventDate = request.EventDate.Date;
        ev.StartTime = request.StartTime;
        ev.EndTime = request.EndTime;
        ev.Venue = request.Venue.Trim();
        ev.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        ev.MaxCapacity = request.MaxCapacity;
        ev.Price = request.Price;
        ev.RegistrationDeadline = request.RegistrationDeadline;

        await _dbContext.SaveChangesAsync(cancellationToken);

        ev.Category = category;
        var mapped = await MapEventsToDtosAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task DeleteEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await GetOwnedEventAsync(id, actingUserId, isAdmin, cancellationToken);

        var hasActiveBookings = await _dbContext.Bookings.AnyAsync(
            b => b.EventId == id && b.Status != BookingStatus.Cancelled,
            cancellationToken);

        if (hasActiveBookings)
        {
            throw new BadRequestException(
                "Cannot delete an event with active or waitlisted bookings. Cancel the event instead so participants are notified.");
        }

        var existingBookings = await _dbContext.Bookings
            .Where(b => b.EventId == id)
            .ToListAsync(cancellationToken);

        if (existingBookings.Count > 0)
        {
            _dbContext.Bookings.RemoveRange(existingBookings);
        }

        _dbContext.Events.Remove(ev);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<EventDto> PublishEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await GetOwnedEventAsync(id, actingUserId, isAdmin, cancellationToken);

        if (ev.Status != EventStatus.Draft)
        {
            throw new BadRequestException($"Only Draft events can be published. Current status: {ev.Status}.");
        }

        if (ev.EventDate.Date < DateTime.UtcNow.Date)
        {
            throw new BadRequestException("Cannot publish an event whose date has already passed.");
        }

        if (ev.RegistrationDeadline <= DateTime.UtcNow)
        {
            throw new BadRequestException("Update the registration deadline to a future date before publishing.");
        }

        ev.Status = EventStatus.Published;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsToDtosAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> UnpublishEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await GetOwnedEventAsync(id, actingUserId, isAdmin, cancellationToken);

        if (ev.Status != EventStatus.Published)
        {
            throw new BadRequestException($"Only Published events can be unpublished. Current status: {ev.Status}.");
        }

        var hasActiveBookings = await _dbContext.Bookings.AnyAsync(
            b => b.EventId == id && b.Status != BookingStatus.Cancelled,
            cancellationToken);

        if (hasActiveBookings)
        {
            throw new BadRequestException(
                "Cannot unpublish an event that already has registered or waitlisted participants. Cancel the event instead.");
        }

        ev.Status = EventStatus.Draft;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsToDtosAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> CancelEventAsync(
        Guid id,
        string? reason,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await GetOwnedEventAsync(id, actingUserId, isAdmin, cancellationToken);

        if (ev.Status == EventStatus.Cancelled || ev.Status == EventStatus.Completed)
        {
            throw new BadRequestException($"Cannot cancel an event with status '{ev.Status}'.");
        }

        var utcNow = DateTime.UtcNow;
        ev.Status = EventStatus.Cancelled;
        ev.CurrentRegistrationCount = 0;

        var activeBookings = await _dbContext.Bookings
            .Where(b => b.EventId == id && b.Status != BookingStatus.Cancelled)
            .ToListAsync(cancellationToken);

        var reasonNote = string.IsNullOrWhiteSpace(reason) ? string.Empty : $" Reason: {reason.Trim()}";

        foreach (var booking in activeBookings)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.WaitlistPosition = null;
            booking.CancelledAt = utcNow;

            _dbContext.Notifications.Add(new Notification
            {
                UserId = booking.UserId,
                EventId = ev.Id,
                Title = $"Event Cancelled: {ev.Title}",
                Message = $"'{ev.Title}' scheduled for {ev.EventDate:yyyy-MM-dd} has been cancelled.{reasonNote}",
                Type = NotificationType.EventCancelled,
                IsRead = false
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsToDtosAsync([ev], cancellationToken);
        return mapped[0];
    }

    public async Task<EventDto> CompleteEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var ev = await GetOwnedEventAsync(id, actingUserId, isAdmin, cancellationToken);

        if (ev.Status != EventStatus.Published)
        {
            throw new BadRequestException("Only Published events can be marked as Completed.");
        }

        ev.Status = EventStatus.Completed;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var mapped = await MapEventsToDtosAsync([ev], cancellationToken);
        return mapped[0];
    }

    private async Task<Event> GetOwnedEventAsync(
        Guid eventId,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var ev = await _dbContext.Events
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
            ?? throw new NotFoundException($"Event '{eventId}' was not found.");

        if (!isAdmin && ev.OrganiserId != actingUserId)
        {
            throw new ForbiddenException("You can only modify events that you created.");
        }

        return ev;
    }

    private async Task<IReadOnlyList<EventDto>> MapEventsToDtosAsync(
        IReadOnlyList<Event> events,
        CancellationToken cancellationToken)
    {
        if (events.Count == 0)
        {
            return Array.Empty<EventDto>();
        }

        var organiserIds = events.Select(e => e.OrganiserId).Distinct().ToList();
        var eventIds = events.Select(e => e.Id).Distinct().ToList();

        var organisers = await _dbContext.Users
            .AsNoTracking()
            .Where(u => organiserIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName })
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);

        var waitlistCounts = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => eventIds.Contains(b.EventId) && b.Status == BookingStatus.Waitlisted)
            .GroupBy(b => b.EventId)
            .Select(g => new { EventId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.EventId, x => x.Count, cancellationToken);

        return events.Select(e => new EventDto
        {
            Id = e.Id,
            Title = e.Title,
            Description = e.Description,
            CategoryId = e.CategoryId,
            CategoryName = e.Category?.Name ?? string.Empty,
            EventDate = e.EventDate,
            StartTime = e.StartTime,
            EndTime = e.EndTime,
            Venue = e.Venue,
            ImageUrl = e.ImageUrl,
            OrganiserId = e.OrganiserId,
            OrganiserName = organisers.GetValueOrDefault(e.OrganiserId, "Unknown Organiser"),
            MaxCapacity = e.MaxCapacity,
            Price = e.Price,
            CurrentRegistrationCount = e.CurrentRegistrationCount,
            WaitlistCount = waitlistCounts.GetValueOrDefault(e.Id, 0),
            RegistrationDeadline = e.RegistrationDeadline,
            Status = e.Status,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt
        }).ToList();
    }
}
