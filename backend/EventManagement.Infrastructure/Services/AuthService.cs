using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.Interfaces;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using AppRoles = EventManagement.Domain.Constants.Roles;

namespace EventManagement.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtTokenService jwtTokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existing is not null)
        {
            throw new ConflictException("An account with this email address already exists.");
        }

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            UserName = normalizedEmail,
            Department = request.Department?.Trim(),
            JobTitle = request.JobTitle?.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            IsActive = true,
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw CreateValidationException(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Participant);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            throw CreateValidationException(roleResult);
        }

        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("Your account has been deactivated. Contact a Super Admin.");
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            throw new ForbiddenException(
                "Account temporarily locked due to multiple failed login attempts. Try again later.");
        }

        if (!signInResult.Succeeded)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        return await BuildAuthResponseAsync(user);
    }

    public async Task<UserProfileDto> GetCurrentProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User account was not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return MapToProfileDto(user, roles);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User account was not found.");

        user.FullName = request.FullName.Trim();
        user.Department = request.Department?.Trim();
        user.JobTitle = request.JobTitle?.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw CreateValidationException(result);
        }

        var roles = await _userManager.GetRolesAsync(user);
        return MapToProfileDto(user, roles);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User account was not found.");

        var result = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!result.Succeeded)
        {
            throw CreateValidationException(result);
        }
    }

    public async Task<ForgotPasswordResponseDto> ForgotPasswordAsync(
        ForgotPasswordDto request,
        bool includeDebugToken,
        CancellationToken cancellationToken = default)
    {
        const string genericMessage =
            "If an account with that email exists, password reset instructions have been generated.";

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            return new ForgotPasswordResponseDto { Message = genericMessage };
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        return new ForgotPasswordResponseDto
        {
            Message = genericMessage,
            ResetToken = includeDebugToken ? token : null
        };
    }

    public async Task ResetPasswordAsync(
        ResetPasswordDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim())
            ?? throw new BadRequestException("Invalid password reset request.");

        var result = await _userManager.ResetPasswordAsync(
            user,
            request.Token,
            request.NewPassword);

        if (!result.Succeeded)
        {
            throw CreateValidationException(result);
        }
    }

    private async Task<AuthResponseDto> BuildAuthResponseAsync(ApplicationUser user)
    {
        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var tokenResult = _jwtTokenService.GenerateToken(
            user.Id,
            user.Email!,
            user.FullName,
            roles);

        return new AuthResponseDto
        {
            AccessToken = tokenResult.Token,
            ExpiresAtUtc = tokenResult.ExpiresAtUtc,
            User = MapToProfileDto(user, roles)
        };
    }

    internal static UserProfileDto MapToProfileDto(ApplicationUser user, IEnumerable<string> roles)
    {
        return new UserProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Department = user.Department,
            JobTitle = user.JobTitle,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            Roles = roles.ToList()
        };
    }

    private static ValidationAppException CreateValidationException(IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        return new ValidationAppException(errors);
    }
}
