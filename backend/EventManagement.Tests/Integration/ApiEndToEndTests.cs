using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.DTOs.Notifications;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Domain.Enums;

namespace EventManagement.Tests.Integration;

public class ApiEndToEndTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ApiEndToEndTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_ShouldReturnOk()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoints_ShouldReturnUnauthorizedAndForbiddenAppropriately()
    {
        await _factory.SeedRolesAndStaffAsync();
        var client = _factory.CreateClient();

        // Unauthenticated -> 401
        var unauthUsers = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthUsers.StatusCode);

        // Weak password -> 400 ProblemDetails
        var badReg = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "Weak Pass",
            Email = "weak@xyzevents.com",
            Password = "123",
            ConfirmPassword = "123"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badReg.StatusCode);

        // Register Participant -> 201 + JWT
        var regRes = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "Riya Patel",
            Email = $"riya_{Guid.NewGuid():N}@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);
        var auth = await regRes.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);

        // Participant accessing Admin Users or Organiser Events -> 403 Forbidden
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        var forbiddenUsers = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenUsers.StatusCode);

        var forbiddenCreateEvent = await client.PostAsJsonAsync("/api/events", new CreateEventDto
        {
            Title = "Blocked Event",
            Description = "Participants cannot create events",
            CategoryId = _factory.SeededCategoryId,
            EventDate = DateTime.UtcNow.Date.AddDays(5),
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Venue = "Room 1",
            MaxCapacity = 10,
            RegistrationDeadline = DateTime.UtcNow.AddDays(3)
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreateEvent.StatusCode);
    }

    [Fact]
    public async Task FullEventBookingWaitlistPromotionAttendanceAndReportingFlow_ShouldSucceedEndToEnd()
    {
        await _factory.SeedRolesAndStaffAsync();

        var organiserClient = _factory.CreateClient();
        var p1Client = _factory.CreateClient();
        var p2Client = _factory.CreateClient();

        // 1. Organiser logs in
        var orgLogin = await organiserClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "organiser@xyzevents.com",
            Password = "Organiser@123!"
        });
        orgLogin.EnsureSuccessStatusCode();
        var orgAuth = await orgLogin.Content.ReadFromJsonAsync<AuthResponseDto>();
        organiserClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", orgAuth!.AccessToken);

        // 2. Organiser creates & publishes a capacity-1 event
        var eventDate = DateTime.UtcNow.Date.AddDays(10);
        var createEventRes = await organiserClient.PostAsJsonAsync("/api/events", new CreateEventDto
        {
            Title = "E2E Capstone Architecture Lab",
            Description = "End-to-end verification event.",
            CategoryId = _factory.SeededCategoryId,
            EventDate = eventDate,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(13, 0, 0),
            Venue = "Lab Alpha",
            MaxCapacity = 1,
            RegistrationDeadline = eventDate.AddDays(-1),
            PublishImmediately = true
        });
        Assert.Equal(HttpStatusCode.Created, createEventRes.StatusCode);
        var createdEvent = await createEventRes.Content.ReadFromJsonAsync<EventDto>();
        Assert.NotNull(createdEvent);

        // 3. Register two participants
        var p1Reg = await p1Client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "Participant One",
            Email = $"p1_{Guid.NewGuid():N}@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });
        p1Reg.EnsureSuccessStatusCode();
        var p1Auth = await p1Reg.Content.ReadFromJsonAsync<AuthResponseDto>();
        p1Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", p1Auth!.AccessToken);

        var p2Reg = await p2Client.PostAsJsonAsync("/api/auth/register", new RegisterRequestDto
        {
            FullName = "Participant Two",
            Email = $"p2_{Guid.NewGuid():N}@xyzevents.com",
            Password = "Password@123",
            ConfirmPassword = "Password@123"
        });
        p2Reg.EnsureSuccessStatusCode();
        var p2Auth = await p2Reg.Content.ReadFromJsonAsync<AuthResponseDto>();
        p2Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", p2Auth!.AccessToken);

        // 4. P1 books -> Confirmed; P2 books -> Waitlisted #1
        var b1Res = await p1Client.PostAsJsonAsync("/api/bookings", new CreateBookingDto { EventId = createdEvent!.Id });
        Assert.Equal(HttpStatusCode.Created, b1Res.StatusCode);
        var b1 = await b1Res.Content.ReadFromJsonAsync<BookingDto>();
        Assert.Equal(BookingStatus.Confirmed, b1!.Status);

        var b2Res = await p2Client.PostAsJsonAsync("/api/bookings", new CreateBookingDto { EventId = createdEvent.Id });
        Assert.Equal(HttpStatusCode.Created, b2Res.StatusCode);
        var b2 = await b2Res.Content.ReadFromJsonAsync<BookingDto>();
        Assert.Equal(BookingStatus.Waitlisted, b2!.Status);
        Assert.Equal(1, b2.WaitlistPosition);

        // 5. P1 cancels -> P2 automatically promoted + notified
        var cancelRes = await p1Client.PostAsync($"/api/bookings/{b1.Id}/cancel", null);
        cancelRes.EnsureSuccessStatusCode();

        var p2BookingCheck = await p2Client.GetFromJsonAsync<BookingDto>($"/api/bookings/{b2.Id}");
        Assert.Equal(BookingStatus.Confirmed, p2BookingCheck!.Status);
        Assert.Null(p2BookingCheck.WaitlistPosition);

        var p2Notifs = await p2Client.GetFromJsonAsync<PagedResult<NotificationDto>>("/api/notifications");
        Assert.Contains(p2Notifs!.Items, n => n.Type == NotificationType.WaitlistPromoted);

        // 6. Organiser marks P2 Present & checks Reports Overview
        var attRes = await organiserClient.PatchAsJsonAsync(
            $"/api/bookings/{b2.Id}/attendance",
            new UpdateAttendanceDto { AttendanceStatus = AttendanceStatus.Present });
        attRes.EnsureSuccessStatusCode();

        var report = await organiserClient.GetFromJsonAsync<ReportsOverviewDto>("/api/reports/overview");
        Assert.NotNull(report);
        var evReport = report!.EventReports.Single(r => r.EventId == createdEvent.Id);
        Assert.Equal(1, evReport.ConfirmedCount);
        Assert.Equal(1, evReport.CancelledCount);
        Assert.Equal(1, evReport.PresentCount);
        Assert.Equal(100.0, evReport.CapacityUtilisationPercent);
    }
}
