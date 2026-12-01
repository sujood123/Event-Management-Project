using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.DTOs.Users;

namespace EventManagement.Application.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserProfileDto>> GetUsersAsync(UserFilterQueryDto query, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> AssignRoleAsync(Guid targetUserId, string roleName, Guid actingUserId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateUserStatusAsync(Guid targetUserId, bool isActive, Guid actingUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);
}
