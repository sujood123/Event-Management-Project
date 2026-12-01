using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Notifications;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _dbContext;

    public NotificationService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(
        Guid userId,
        NotificationFilterQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var notificationsQuery = _dbContext.Notifications
            .AsNoTracking()
            .Include(n => n.Event)
            .Where(n => n.UserId == userId);

        if (query.UnreadOnly)
        {
            notificationsQuery = notificationsQuery.Where(n => !n.IsRead);
        }

        var totalCount = await notificationsQuery.CountAsync(cancellationToken);

        var items = await notificationsQuery
            .OrderByDescending(n => n.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                UserId = n.UserId,
                EventId = n.EventId,
                EventTitle = n.Event != null ? n.Event.Title : null,
                Title = n.Title,
                Message = n.Message,
                Type = n.Type,
                IsRead = n.IsRead,
                ReadAt = n.ReadAt,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
    }

    public async Task<NotificationDto> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.Notifications
            .Include(n => n.Event)
            .FirstOrDefaultAsync(n => n.Id == notificationId, cancellationToken)
            ?? throw new NotFoundException($"Notification '{notificationId}' was not found.");

        if (notification.UserId != userId)
        {
            throw new ForbiddenException("You do not have permission to modify this notification.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new NotificationDto
        {
            Id = notification.Id,
            UserId = notification.UserId,
            EventId = notification.EventId,
            EventTitle = notification.Event?.Title,
            Title = notification.Title,
            Message = notification.Message,
            Type = notification.Type,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt,
            CreatedAt = notification.CreatedAt
        };
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var unread = await _dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        if (unread.Count == 0) return 0;

        var utcNow = DateTime.UtcNow;
        foreach (var item in unread)
        {
            item.IsRead = true;
            item.ReadAt = utcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return unread.Count;
    }

    public async Task<ReminderDispatchResultDto> SendEventRemindersAsync(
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
            throw new ForbiddenException("You can only send reminders for events you organise.");
        }

        if (ev.Status != EventStatus.Published)
        {
            throw new BadRequestException("Reminders can only be sent for Published events.");
        }

        var confirmedUserIds = await _dbContext.Bookings
            .AsNoTracking()
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed)
            .Select(b => b.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var participantId in confirmedUserIds)
        {
            _dbContext.Notifications.Add(new Notification
            {
                UserId = participantId,
                EventId = ev.Id,
                Title = $"Event Reminder: {ev.Title}",
                Message = $"Reminder: '{ev.Title}' takes place on {ev.EventDate:yyyy-MM-dd} at {ev.Venue}.",
                Type = NotificationType.EventReminder
            });
        }

        if (confirmedUserIds.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new ReminderDispatchResultDto
        {
            EventId = eventId,
            NotificationsSent = confirmedUserIds.Count
        };
    }
}
