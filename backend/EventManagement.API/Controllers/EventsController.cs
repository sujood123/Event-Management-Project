using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;
    private readonly ICurrentUserService _currentUserService;

    public EventsController(
        IEventService eventService,
        ICurrentUserService currentUserService)
    {
        _eventService = eventService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<EventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<EventDto>>> GetEvents(
        [FromQuery] EventFilterQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _eventService.GetEventsAsync(
            query,
            _currentUserService.UserId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            _currentUserService.IsInRole(Roles.EventOrganiser),
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> GetEventById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var ev = await _eventService.GetEventByIdAsync(
            id,
            _currentUserService.UserId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            _currentUserService.IsInRole(Roles.EventOrganiser),
            cancellationToken);

        return Ok(ev);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EventDto>> CreateEvent(
        [FromBody] CreateEventDto request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var created = await _eventService.CreateEventAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetEventById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> UpdateEvent(
        Guid id,
        [FromBody] UpdateEventDto request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var updated = await _eventService.UpdateEventAsync(
            id,
            request,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEvent(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        await _eventService.DeleteEventAsync(
            id,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> PublishEvent(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var result = await _eventService.PublishEventAsync(
            id,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/unpublish")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> UnpublishEvent(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var result = await _eventService.UnpublishEventAsync(
            id,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> CancelEvent(
        Guid id,
        [FromBody] CancelEventDto? request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var result = await _eventService.CancelEventAsync(
            id,
            request?.Reason,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> CompleteEvent(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var result = await _eventService.CompleteEventAsync(
            id,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(result);
    }
}
