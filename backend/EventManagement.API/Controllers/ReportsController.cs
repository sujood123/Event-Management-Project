using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ICurrentUserService _currentUserService;

    public ReportsController(
        IReportService reportService,
        ICurrentUserService currentUserService)
    {
        _reportService = reportService;
        _currentUserService = currentUserService;
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(ReportsOverviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ReportsOverviewDto>> GetOverview(CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var report = await _reportService.GetReportsOverviewAsync(
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(report);
    }

    [HttpGet("events/{eventId:guid}/participants")]
    [ProducesResponseType(typeof(IReadOnlyList<ParticipantReportRowDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ParticipantReportRowDto>>> GetEventParticipants(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var rows = await _reportService.GetEventParticipantsReportAsync(
            eventId,
            userId,
            _currentUserService.IsInRole(Roles.SuperAdmin),
            cancellationToken);

        return Ok(rows);
    }
}
