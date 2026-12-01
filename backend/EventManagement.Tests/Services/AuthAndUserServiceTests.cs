using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.DTOs.Users;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using EventManagement.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EventManagement.Tests.Services;

public class AuthAndUserServiceTests
{
    private static ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();
        var dbName = $"AuthTests_{Guid.NewGuid()}";

        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<JwtSettings>(opts =>
        {
            opts.Issuer = "XYZEvents.API";
            opts.Audience = "XYZEvents.Client";
            opts.SecretKey = "UnitTest_SuperSecure_JwtKey_AtLeast32Bytes!";
            opts.ExpiryMinutes = 60;
        });

        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();

        return services.BuildServiceProvider();
    }

    private static async Task EnsureRolesSeededAsync(IServiceProvider sp)
    {
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }
    }

    [Fact]
    public async Task RegisterAndLogin_ShouldReturnJwtAndParticipantRole()
    {
        using var sp = CreateServiceProvider();
        using var scope = sp.CreateScope();
        await EnsureRolesSeededAsync(scope.ServiceProvider);

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var registered = await authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Priya Nair",
            Email = "priya@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123",
            Department = "Product"
        });

        Assert.False(string.IsNullOrWhiteSpace(registered.AccessToken));
        Assert.Contains(Roles.Participant, registered.User.Roles);

        var loggedIn = await authService.LoginAsync(new LoginRequestDto
        {
            Email = "priya@xyzevents.com",
            Password = "Password@123"
        });

        Assert.Equal("priya@xyzevents.com", loggedIn.User.Email);
        Assert.False(string.IsNullOrWhiteSpace(loggedIn.AccessToken));
    }

    [Fact]
    public async Task Register_ShouldThrowConflict_WhenEmailAlreadyExists()
    {
        using var sp = CreateServiceProvider();
        using var scope = sp.CreateScope();
        await EnsureRolesSeededAsync(scope.ServiceProvider);

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var dto = new RegisterRequestDto
        {
            FullName = "Priya Nair",
            Email = "duplicate@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        };

        await authService.RegisterAsync(dto);

        await Assert.ThrowsAsync<ConflictException>(() => authService.RegisterAsync(dto));
    }

    [Fact]
    public async Task Login_ShouldThrowUnauthorized_WhenPasswordIncorrect()
    {
        using var sp = CreateServiceProvider();
        using var scope = sp.CreateScope();
        await EnsureRolesSeededAsync(scope.ServiceProvider);

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        await authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Priya Nair",
            Email = "loginfail@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            authService.LoginAsync(new LoginRequestDto
            {
                Email = "loginfail@xyzevents.com",
                Password = "WrongPassword@999"
            }));
    }

    [Fact]
    public async Task AssignRoleAndDeactivate_ShouldWorkAndBlockDeactivatedLogin()
    {
        using var sp = CreateServiceProvider();
        using var scope = sp.CreateScope();
        await EnsureRolesSeededAsync(scope.ServiceProvider);

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

        var registered = await authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Karan Mehta",
            Email = "karan@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });

        var adminId = Guid.NewGuid();
        var promoted = await userService.AssignRoleAsync(registered.User.Id, Roles.EventOrganiser, adminId);
        Assert.Single(promoted.Roles);
        Assert.Contains(Roles.EventOrganiser, promoted.Roles);

        var deactivated = await userService.UpdateUserStatusAsync(registered.User.Id, isActive: false, adminId);
        Assert.False(deactivated.IsActive);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            authService.LoginAsync(new LoginRequestDto
            {
                Email = "karan@xyzevents.com",
                Password = "Password@123"
            }));
    }

    [Fact]
    public async Task AssignRole_ShouldPreventAdminFromDemotingSelf()
    {
        using var sp = CreateServiceProvider();
        using var scope = sp.CreateScope();
        await EnsureRolesSeededAsync(scope.ServiceProvider);

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

        var registered = await authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Admin User",
            Email = "admin@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });

        await Assert.ThrowsAsync<BadRequestException>(() =>
            userService.AssignRoleAsync(registered.User.Id, Roles.Participant, registered.User.Id));
    }

    [Fact]
    public async Task GetUsersAsync_ShouldFilterByRoleAndSearch()
    {
        using var sp = CreateServiceProvider();
        using var scope = sp.CreateScope();
        await EnsureRolesSeededAsync(scope.ServiceProvider);

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

        var u1 = await authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Organiser One",
            Email = "org1@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });
        await authService.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Participant Two",
            Email = "part2@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });

        await userService.AssignRoleAsync(u1.User.Id, Roles.EventOrganiser, Guid.NewGuid());

        var result = await userService.GetUsersAsync(new UserFilterQueryDto
        {
            Role = Roles.EventOrganiser,
            Search = "Organiser"
        });

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("org1@xyzevents.com", result.Items[0].Email);
    }
}
