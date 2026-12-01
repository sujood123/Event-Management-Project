using EventManagement.Application.DTOs.Dashboards;

namespace EventManagement.Application.Interfaces;

public interface IDashboardService
{
    Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default);
    Task<OrganiserDashboardDto> GetOrganiserDashboardAsync(Guid organiserId, CancellationToken cancellationToken = default);
    Task<ParticipantDashboardDto> GetParticipantDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
}
