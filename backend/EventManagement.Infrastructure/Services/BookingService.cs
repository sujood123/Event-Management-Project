using System.Data;
using System.Security.Cryptography;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EventManagement.Infrastructure.Services;

public class BookingService : IBookingService
{
    private const int MaxConcurrencyRetries = 3;
    private readonly ApplicationDbContext _dbContext;

    public BookingService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BookingDto> CreateBookingAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            IDbContextTransaction? transaction = null;
            if (_dbContext.Database.IsRelational())
            {
                transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);
            }

            try
            {
                var ev = await _dbContext.Events
                    .Include(e => e.Category)
                    .FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken)
                    ?? throw new NotFoundException($"Event '{eventId}' was not found.");

                if (ev.Status != EventStatus.Published)
                {
                    throw new BadRequestException(
                        $"Bookings are only allowed for published events. Current status: {ev.Status}.");
                }

                var utcNow = DateTime.UtcNow;
                if (utcNow > ev.RegistrationDeadline)
                {
                    throw new BadRequestException("The registration deadline for this event has passed.");
                }

                if (ev.EventDate.Date.Add(ev.StartTime) <= utcNow)
                {
                    throw new BadRequestException("This event has already started or passed.");
                }

                var hasExistingActiveBooking = await _dbContext.Bookings.AnyAsync(
                    b => b.EventId == eventId &&
                         b.UserId == userId &&
                         b.Status != BookingStatus.Cancelled,
                    cancellationToken);

                if (hasExistingActiveBooking)
                {
                    throw new ConflictException("You already have an active registration or waitlist entry for this event.");
                }

                var booking = new Booking
                {
                    EventId = eventId,
                    UserId = userId,
                    BookingReference = GenerateBookingReference(utcNow),
                    AttendanceStatus = AttendanceStatus.Pending,
                    BookedAt = utcNow
                };

                if (ev.CurrentRegistrationCount < ev.MaxCapacity)
                {
                    ev.CurrentRegistrationCount += 1;
                    booking.Status = BookingStatus.Confirmed;
                    booking.WaitlistPosition = null;

                    _dbContext.Notifications.Add(new Notification
                    {
                        UserId = userId,
                        EventId = eventId,
                        Title = $"Booking Confirmed: {ev.Title}",
                        Message = $"Your seat for '{ev.Title}' on {ev.EventDate:yyyy-MM-dd} is confirmed (Ref: {booking.BookingReference}).",
                        Type = NotificationType.BookingConfirmed
                    });
                }
                else
                {
                    var currentMaxPos = await _dbContext.Bookings
                        .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
                        .MaxAsync(b => (int?)b.WaitlistPosition, cancellationToken) ?? 0;

                    booking.Status = BookingStatus.Waitlisted;
                    booking.WaitlistPosition = currentMaxPos + 1;

                    _dbContext.Notifications.Add(new Notification
                    {
                        UserId = userId,
                        EventId = eventId,
                        Title = $"Added to Waitlist: {ev.Title}",
                        Message = $"'{ev.Title}' is currently full. You are #{booking.WaitlistPosition} on the waitlist (Ref: {booking.BookingReference}).",
                        Type = NotificationType.WaitlistAdded
                    });
                }

                _dbContext.Bookings.Add(booking);
                await _dbContext.SaveChangesAsync(cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                var mapped = await MapBookingsToDtosAsync([booking], cancellationToken);
                return mapped[0];
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyRetries)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                _dbContext.ChangeTracker.Clear();
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                throw new ConflictException("You already have an active booking for this event.");
            }
            catch
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                throw;
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }

        throw new ConflictException("Unable to complete booking due to high concurrency. Please try again.");
    }

    public async Task<BookingDto> CancelBookingAsync(
        Guid bookingId,
        Guid actingUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; attempt <= MaxConcurrencyRetries; attempt++)
        {
            IDbContextTransaction? transaction = null;
            if (_dbContext.Database.IsRelational())
            {
                transaction = await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);
            }

            try
            {
                var booking = await _dbContext.Bookings
                    .Include(b => b.Event)
                    .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
                    ?? throw new NotFoundException($"Booking '{bookingId}' was not found.");

                var ev = booking.Event
                    ?? throw new NotFoundException("Associated event was not found.");

                var isOwner = booking.UserId == actingUserId;
                var isEventOrganiser = isOrganiser && ev.OrganiserId == actingUserId;
                if (!isAdmin && !isOwner && !isEventOrganiser)
                {
                    throw new ForbiddenException("You do not have permission to cancel this booking.");
                }

                if (booking.Status == BookingStatus.Cancelled)
                {
                    throw new BadRequestException("This booking is already cancelled.");
                }

                if (ev.Status == EventStatus.Completed || ev.Status == EventStatus.Cancelled)
                {
                    throw new BadRequestException($"Cannot cancel a booking for an event that is {ev.Status}.");
                }

                var previousStatus = booking.Status;
                var utcNow = DateTime.UtcNow;

                booking.Status = BookingStatus.Cancelled;
                booking.WaitlistPosition = null;
                booking.CancelledAt = utcNow;

                _dbContext.Notifications.Add(new Notification
                {
                    UserId = booking.UserId,
                    EventId = ev.Id,
                    Title = $"Booking Cancelled: {ev.Title}",
                    Message = $"Your booking ({booking.BookingReference}) for '{ev.Title}' has been cancelled.",
                    Type = NotificationType.BookingCancelled
                });

                var remainingWaitlist = await _dbContext.Bookings
                    .Where(b => b.EventId == ev.Id && b.Status == BookingStatus.Waitlisted && b.Id != booking.Id)
                    .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
                    .ThenBy(b => b.BookedAt)
                    .ToListAsync(cancellationToken);

                if (previousStatus == BookingStatus.Confirmed)
                {
                    if (remainingWaitlist.Count > 0)
                    {
                        var promoted = remainingWaitlist[0];
                        promoted.Status = BookingStatus.Confirmed;
                        promoted.WaitlistPosition = null;
                        promoted.PromotedAt = utcNow;

                        _dbContext.Notifications.Add(new Notification
                        {
                            UserId = promoted.UserId,
                            EventId = ev.Id,
                            Title = $"Waitlist Promoted: {ev.Title}",
                            Message = $"Good news! A seat opened up for '{ev.Title}' and your booking ({promoted.BookingReference}) is now Confirmed.",
                            Type = NotificationType.WaitlistPromoted
                        });

                        // Re-number remaining waitlisted entries starting at 1
                        for (var i = 1; i < remainingWaitlist.Count; i++)
                        {
                            remainingWaitlist[i].WaitlistPosition = i;
                        }
                    }
                    else
                    {
                        ev.CurrentRegistrationCount = Math.Max(0, ev.CurrentRegistrationCount - 1);
                    }
                }
                else if (previousStatus == BookingStatus.Waitlisted)
                {
                    for (var i = 0; i < remainingWaitlist.Count; i++)
                    {
                        remainingWaitlist[i].WaitlistPosition = i + 1;
                    }
                }

                await _dbContext.SaveChangesAsync(cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                var mapped = await MapBookingsToDtosAsync([booking], cancellationToken);
                return mapped[0];
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyRetries)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                _dbContext.ChangeTracker.Clear();
            }
            catch
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                throw;
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }

        throw new ConflictException("Unable to cancel booking due to concurrent updates. Please try again.");
    }

    public async Task<PagedResult<BookingDto>> GetMyBookingsAsync(
        Guid userId,
        BookingFilterQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var bookingsQuery = _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Where(b => b.UserId == userId);

        return await ExecuteBookingQueryAsync(bookingsQuery, query, cancellationToken);
    }

    public async Task<BookingDto?> GetMyActiveBookingForEventAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var booking = await _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .FirstOrDefaultAsync(
                b => b.EventId == eventId &&
                     b.UserId == userId &&
                     b.Status != BookingStatus.Cancelled,
                cancellationToken);

        if (booking is null) return null;

        var mapped = await MapBookingsToDtosAsync([booking], cancellationToken);
        return mapped[0];
    }

    public async Task<BookingDto> GetBookingByIdAsync(
        Guid bookingId,
        Guid actingUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default)
    {
        var booking = await _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken)
            ?? throw new NotFoundException($"Booking '{bookingId}' was not found.");

        var isOwner = booking.UserId == actingUserId;
        var isEventOrganiser = isOrganiser && booking.Event?.OrganiserId == actingUserId;
        if (!isAdmin && !isOwner && !isEventOrganiser)
        {
            throw new ForbiddenException("You do not have permission to view this booking.");
        }

        var mapped = await MapBookingsToDtosAsync([booking], cancellationToken);
        return mapped[0];
    }

    public async Task<PagedResult<BookingDto>> GetBookingsAsync(
        BookingFilterQueryDto query,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var bookingsQuery = _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .AsQueryable();

        if (!isAdmin)
        {
            bookingsQuery = bookingsQuery.Where(b => b.Event != null && b.Event.OrganiserId == actingUserId);
        }

        return await ExecuteBookingQueryAsync(bookingsQuery, query, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingDto>> GetEventWaitlistAsync(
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
            throw new ForbiddenException("You can only view the waitlist for events you organise.");
        }

        var waitlist = await _dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
            .ThenBy(b => b.BookedAt)
            .ToListAsync(cancellationToken);

        return await MapBookingsToDtosAsync(waitlist, cancellationToken);
    }

    private async Task<PagedResult<BookingDto>> ExecuteBookingQueryAsync(
        IQueryable<Booking> bookingsQuery,
        BookingFilterQueryDto query,
        CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var today = DateTime.UtcNow.Date;

        if (query.EventId.HasValue)
        {
            bookingsQuery = bookingsQuery.Where(b => b.EventId == query.EventId.Value);
        }

        if (query.Status.HasValue)
        {
            bookingsQuery = bookingsQuery.Where(b => b.Status == query.Status.Value);
        }

        switch (query.Timeframe?.ToLowerInvariant())
        {
            case "upcoming":
                bookingsQuery = bookingsQuery.Where(b =>
                    b.Event != null &&
                    b.Event.EventDate >= today &&
                    b.Event.Status != EventStatus.Cancelled &&
                    b.Event.Status != EventStatus.Completed);
                break;
            case "past":
                bookingsQuery = bookingsQuery.Where(b =>
                    b.Event != null &&
                    (b.Event.EventDate < today || b.Event.Status == EventStatus.Completed));
                break;
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            var matchingUserIds = await _dbContext.Users
                .AsNoTracking()
                .Where(u =>
                    u.FullName.ToLower().Contains(term) ||
                    (u.Email != null && u.Email.ToLower().Contains(term)))
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);

            bookingsQuery = bookingsQuery.Where(b =>
                b.BookingReference.ToLower().Contains(term) ||
                (b.Event != null && b.Event.Title.ToLower().Contains(term)) ||
                matchingUserIds.Contains(b.UserId));
        }

        var totalCount = await bookingsQuery.CountAsync(cancellationToken);

        var items = await bookingsQuery
            .OrderByDescending(b => b.BookedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var dtos = await MapBookingsToDtosAsync(items, cancellationToken);

        return new PagedResult<BookingDto>
        {
            Items = dtos,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    private async Task<IReadOnlyList<BookingDto>> MapBookingsToDtosAsync(
        IReadOnlyList<Booking> bookings,
        CancellationToken cancellationToken)
    {
        if (bookings.Count == 0)
        {
            return Array.Empty<BookingDto>();
        }

        var userIds = bookings.Select(b => b.UserId).Distinct().ToList();
        var users = await _dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.Email, u.Department })
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        return bookings.Select(b =>
        {
            users.TryGetValue(b.UserId, out var user);
            return new BookingDto
            {
                Id = b.Id,
                EventId = b.EventId,
                EventTitle = b.Event?.Title ?? string.Empty,
                EventDate = b.Event?.EventDate ?? default,
                StartTime = b.Event?.StartTime ?? default,
                EndTime = b.Event?.EndTime ?? default,
                Venue = b.Event?.Venue ?? string.Empty,
                EventStatus = b.Event?.Status ?? EventStatus.Draft,
                UserId = b.UserId,
                ParticipantName = user?.FullName ?? string.Empty,
                ParticipantEmail = user?.Email ?? string.Empty,
                ParticipantDepartment = user?.Department,
                BookingReference = b.BookingReference,
                Status = b.Status,
                WaitlistPosition = b.WaitlistPosition,
                AttendanceStatus = b.AttendanceStatus,
                BookedAt = b.BookedAt,
                CancelledAt = b.CancelledAt,
                PromotedAt = b.PromotedAt
            };
        }).ToList();
    }

    private static string GenerateBookingReference(DateTime utcNow)
    {
        var suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
        return $"EVT-{utcNow:yyyy}-{suffix}";
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase);
    }
}
