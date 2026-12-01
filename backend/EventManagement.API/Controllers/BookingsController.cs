using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;
    private readonly IAttendanceService _attendanceService;
    private readonly ICurrentUserService _currentUserService;

    public BookingsController(
        IBookingService bookingService,
        IAttendanceService attendanceService,
        ICurrentUserService currentUserService)
    {
        _bookingService = bookingService;
        _attendanceService = attendanceService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingDto>> CreateBooking(
        [FromBody] CreateBookingDto request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var booking = await _bookingService.CreateBookingAsync(request.EventId, userId, cancellationToken);
        return CreatedAtAction(nameof(GetBookingById), new { id = booking.Id }, booking);
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> CancelBooking(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var cancelled = await _bookingService.CancelBookingAsync(
            id,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            _currentUserService.IsInRole(Roles.EventOrganiser),
            cancellationToken);

        return Ok(cancelled);
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(PagedResult<BookingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BookingDto>>> GetMyBookings(
        [FromQuery] BookingFilterQueryDto query,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var result = await _bookingService.GetMyBookingsAsync(userId, query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("my/event/{eventId:guid}")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<BookingDto?>> GetMyActiveBookingForEvent(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var booking = await _bookingService.GetMyActiveBookingForEventAsync(eventId, userId, cancellationToken);
        if (booking is null)
        {
            return NoContent();
        }

        return Ok(booking);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> GetBookingById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var booking = await _bookingService.GetBookingByIdAsync(
            id,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            _currentUserService.IsInRole(Roles.EventOrganiser),
            cancellationToken);

        return Ok(booking);
    }

    [HttpGet]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(PagedResult<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<BookingDto>>> GetBookings(
        [FromQuery] BookingFilterQueryDto query,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var result = await _bookingService.GetBookingsAsync(
            query,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("/api/events/{eventId:guid}/bookings")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(PagedResult<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<BookingDto>>> GetEventBookings(
        Guid eventId,
        [FromQuery] BookingFilterQueryDto query,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        query.EventId = eventId;
        var result = await _bookingService.GetBookingsAsync(
            query,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("/api/events/{eventId:guid}/waitlist")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> GetEventWaitlist(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var waitlist = await _bookingService.GetEventWaitlistAsync(
            eventId,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(waitlist);
    }

    [HttpPatch("{id:guid}/attendance")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> UpdateAttendance(
        Guid id,
        [FromBody] UpdateAttendanceDto request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var updated = await _attendanceService.UpdateAttendanceAsync(
            id,
            request.AttendanceStatus,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(updated);
    }
}
