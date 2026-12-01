using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EventManagement.Tests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"IntegrationTests_{Guid.NewGuid()}";
    public Guid SeededCategoryId { get; } = Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "XYZEvents.API",
                ["Jwt:Audience"] = "XYZEvents.Client",
                ["Jwt:SecretKey"] = "IntegrationTest_JwtSecretKey_AtLeast32BytesLong!",
                ["Jwt:ExpiryMinutes"] = "60",
                ["SeedDatabaseOnStartup"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            var efDescriptors = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    (d.ServiceType.IsGenericType &&
                     d.ServiceType.GetGenericTypeDefinition().Name.StartsWith("IDbContextOptionsConfiguration") &&
                     d.ServiceType.GenericTypeArguments[0] == typeof(ApplicationDbContext)))
                .ToList();

            foreach (var descriptor in efDescriptors)
            {
                services.Remove(descriptor);
            }

            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    public async Task SeedRolesAndStaffAsync()
    {
        using var scope = Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        if (!await db.EventCategories.AnyAsync(c => c.Id == SeededCategoryId))
        {
            db.EventCategories.Add(new EventCategory
            {
                Id = SeededCategoryId,
                Name = "Technical Conference",
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        await EnsureUserAsync(userManager, "admin@xyzevents.com", "Admin@123!", "Super Admin", Roles.SuperAdmin);
        await EnsureUserAsync(userManager, "organiser@xyzevents.com", "Organiser@123!", "Event Organiser", Roles.EventOrganiser);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        if (await userManager.FindByEmailAsync(email) is not null) return;

        var user = new ApplicationUser
        {
            FullName = fullName,
            Email = email,
            UserName = email,
            EmailConfirmed = true,
            IsActive = true
        };
        var res = await userManager.CreateAsync(user, password);
        if (res.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }
}
