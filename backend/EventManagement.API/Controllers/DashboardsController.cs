using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Dashboards;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardsController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly ICurrentUserService _currentUserService;

    public DashboardsController(
        IDashboardService dashboardService,
        ICurrentUserService currentUserService)
    {
        _dashboardService = dashboardService;
        _currentUserService = currentUserService;
    }

    [HttpGet("admin")]
    [Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType(typeof(AdminDashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminDashboardDto>> GetAdminDashboard(CancellationToken cancellationToken)
    {
        var dto = await _dashboardService.GetAdminDashboardAsync(cancellationToken);
        return Ok(dto);
    }

    [HttpGet("organiser")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}")]
    [ProducesResponseType(typeof(OrganiserDashboardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<OrganiserDashboardDto>> GetOrganiserDashboard(CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var dto = await _dashboardService.GetOrganiserDashboardAsync(userId, cancellationToken);
        return Ok(dto);
    }

    [HttpGet("participant")]
    [ProducesResponseType(typeof(ParticipantDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ParticipantDashboardDto>> GetParticipantDashboard(CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException("User identity could not be resolved.");

        var dto = await _dashboardService.GetParticipantDashboardAsync(userId, cancellationToken);
        return Ok(dto);
    }
}
