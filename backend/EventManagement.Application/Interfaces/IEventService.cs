using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Events;

namespace EventManagement.Application.Interfaces;

public interface IEventService
{
    Task<PagedResult<EventDto>> GetEventsAsync(
        EventFilterQueryDto query,
        Guid? currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default);

    Task<EventDto> GetEventByIdAsync(
        Guid id,
        Guid? currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default);

    Task<EventDto> CreateEventAsync(
        CreateEventDto request,
        Guid organiserId,
        CancellationToken cancellationToken = default);

    Task<EventDto> UpdateEventAsync(
        Guid id,
        UpdateEventDto request,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task DeleteEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> PublishEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> UnpublishEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> CancelEventAsync(
        Guid id,
        string? reason,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> CompleteEventAsync(
        Guid id,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
