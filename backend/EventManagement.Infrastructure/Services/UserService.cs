using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.DTOs.Users;
using EventManagement.Application.Interfaces;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AppRoles = EventManagement.Domain.Constants.Roles;

namespace EventManagement.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;

    public UserService(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<PagedResult<UserProfileDto>> GetUsersAsync(
        UserFilterQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var usersQuery = _dbContext.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            usersQuery = usersQuery.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                (u.Department != null && u.Department.ToLower().Contains(term)));
        }

        if (query.IsActive.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var normalizedRole = query.Role.Trim().ToUpperInvariant();
            usersQuery = from u in usersQuery
                         join ur in _dbContext.UserRoles on u.Id equals ur.UserId
                         join r in _dbContext.Roles on ur.RoleId equals r.Id
                         where r.NormalizedName == normalizedRole
                         select u;
        }

        var totalCount = await usersQuery.CountAsync(cancellationToken);

        var pagedUsers = await usersQuery
            .OrderByDescending(u => u.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var userIds = pagedUsers.Select(u => u.Id).ToList();

        var rolesByUserId = await (
            from ur in _dbContext.UserRoles.AsNoTracking()
            join r in _dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId)
            select new { ur.UserId, RoleName = r.Name! }
        ).ToListAsync(cancellationToken);

        var roleLookup = rolesByUserId
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.RoleName).ToList());

        var items = pagedUsers.Select(u =>
        {
            var roles = roleLookup.TryGetValue(u.Id, out var r) ? r : Array.Empty<string>();
            return AuthService.MapToProfileDto(u, roles);
        }).ToList();

        return new PagedResult<UserProfileDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserProfileDto> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException($"User with ID '{userId}' was not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return AuthService.MapToProfileDto(user, roles);
    }

    public async Task<UserProfileDto> AssignRoleAsync(
        Guid targetUserId,
        string roleName,
        Guid actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (!AppRoles.All.Contains(roleName))
        {
            throw new BadRequestException($"Invalid role '{roleName}'.");
        }

        var user = await _userManager.FindByIdAsync(targetUserId.ToString())
            ?? throw new NotFoundException($"User with ID '{targetUserId}' was not found.");

        if (targetUserId == actingUserId && roleName != AppRoles.SuperAdmin)
        {
            throw new BadRequestException("You cannot remove your own SuperAdmin role.");
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            throw new NotFoundException($"Role '{roleName}' does not exist.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                throw new BadRequestException(string.Join("; ", removeResult.Errors.Select(e => e.Description)));
            }
        }

        var addResult = await _userManager.AddToRoleAsync(user, roleName);
        if (!addResult.Succeeded)
        {
            throw new BadRequestException(string.Join("; ", addResult.Errors.Select(e => e.Description)));
        }

        var updatedRoles = await _userManager.GetRolesAsync(user);
        return AuthService.MapToProfileDto(user, updatedRoles);
    }

    public async Task<UserProfileDto> UpdateUserStatusAsync(
        Guid targetUserId,
        bool isActive,
        Guid actingUserId,
        CancellationToken cancellationToken = default)
    {
        if (targetUserId == actingUserId && !isActive)
        {
            throw new BadRequestException("You cannot deactivate your own SuperAdmin account.");
        }

        var user = await _userManager.FindByIdAsync(targetUserId.ToString())
            ?? throw new NotFoundException($"User with ID '{targetUserId}' was not found.");

        user.IsActive = isActive;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new BadRequestException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        var roles = await _userManager.GetRolesAsync(user);
        return AuthService.MapToProfileDto(user, roles);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return await _roleManager.Roles
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoleDto
            {
                Id = r.Id,
                Name = r.Name!
            })
            .ToListAsync(cancellationToken);
    }
}
