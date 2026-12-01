using EventManagement.API.Controllers;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;

namespace EventManagement.Tests.Security;

public class AuthorizationAttributeTests
{
    [Fact]
    public void UsersController_ShouldRequireSuperAdminRole()
    {
        var attr = typeof(UsersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal(Roles.SuperAdmin, attr.Roles);
    }

    [Fact]
    public void RolesController_ShouldRequireSuperAdminRole()
    {
        var attr = typeof(RolesController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal(Roles.SuperAdmin, attr.Roles);
    }

    [Fact]
    public void AuthController_ProtectedEndpoints_ShouldRequireAuthorization()
    {
        var profileAttr = typeof(AuthController)
            .GetMethod(nameof(AuthController.GetProfile))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true);

        var changePwdAttr = typeof(AuthController)
            .GetMethod(nameof(AuthController.ChangePassword))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true);

        Assert.NotEmpty(profileAttr);
        Assert.NotEmpty(changePwdAttr);
    }

    [Fact]
    public void EventsController_WriteEndpoints_ShouldRequireAdminOrOrganiser()
    {
        var expectedRoles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}";
        var methods = new[]
        {
            nameof(EventsController.CreateEvent),
            nameof(EventsController.UpdateEvent),
            nameof(EventsController.DeleteEvent),
            nameof(EventsController.PublishEvent),
            nameof(EventsController.UnpublishEvent),
            nameof(EventsController.CancelEvent),
            nameof(EventsController.CompleteEvent)
        };

        foreach (var methodName in methods)
        {
            var attr = typeof(EventsController)
                .GetMethod(methodName)!
                .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .Single();

            Assert.Equal(expectedRoles, attr.Roles);
        }
    }

    [Fact]
    public void BookingsController_AdminOrganiserEndpoints_ShouldRequireAdminOrOrganiser()
    {
        var expectedRoles = $"{Roles.SuperAdmin},{Roles.EventOrganiser}";
        var methods = new[]
        {
            nameof(BookingsController.GetBookings),
            nameof(BookingsController.GetEventBookings),
            nameof(BookingsController.GetEventWaitlist)
        };

        foreach (var methodName in methods)
        {
            var attr = typeof(BookingsController)
                .GetMethod(methodName)!
                .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
                .Cast<AuthorizeAttribute>()
                .Single();

            Assert.Equal(expectedRoles, attr.Roles);
        }
    }

    [Fact]
    public void ReportsAndDashboards_ShouldEnforceRoleRestrictions()
    {
        var reportsAttr = typeof(ReportsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();
        Assert.Equal($"{Roles.SuperAdmin},{Roles.EventOrganiser}", reportsAttr.Roles);

        var adminDashAttr = typeof(DashboardsController)
            .GetMethod(nameof(DashboardsController.GetAdminDashboard))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();
        Assert.Equal(Roles.SuperAdmin, adminDashAttr.Roles);

        var attendanceAttr = typeof(BookingsController)
            .GetMethod(nameof(BookingsController.UpdateAttendance))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();
        Assert.Equal($"{Roles.SuperAdmin},{Roles.EventOrganiser}", attendanceAttr.Roles);
    }
}
