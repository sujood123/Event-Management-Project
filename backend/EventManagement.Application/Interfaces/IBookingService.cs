using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Bookings;

namespace EventManagement.Application.Interfaces;

public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<BookingDto> CancelBookingAsync(
        Guid bookingId,
        Guid actingUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BookingDto>> GetMyBookingsAsync(
        Guid userId,
        BookingFilterQueryDto query,
        CancellationToken cancellationToken = default);

    Task<BookingDto?> GetMyActiveBookingForEventAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<BookingDto> GetBookingByIdAsync(
        Guid bookingId,
        Guid actingUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BookingDto>> GetBookingsAsync(
        BookingFilterQueryDto query,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingDto>> GetEventWaitlistAsync(
        Guid eventId,
        Guid actingUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
