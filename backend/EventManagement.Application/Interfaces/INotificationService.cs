using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Notifications;

namespace EventManagement.Application.Interfaces;

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(
        Guid userId,
        NotificationFilterQueryDto query,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationDto> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ReminderDispatchResultDto> SendEventRemindersAsync(
        Guid eventId,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
