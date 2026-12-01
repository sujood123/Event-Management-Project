using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Validators;

namespace EventManagement.Tests.Validators;

public class EventValidatorsTests
{
    [Fact]
    public void CreateEventValidator_ShouldPass_ForValidEvent()
    {
        var validator = new CreateEventValidator();
        var eventDate = DateTime.UtcNow.Date.AddDays(10);

        var dto = new CreateEventDto
        {
            Title = ".NET 8 Architecture Summit",
            Description = "Deep dive into Clean Architecture and EF Core.",
            CategoryId = Guid.NewGuid(),
            EventDate = eventDate,
            StartTime = new TimeSpan(9, 30, 0),
            EndTime = new TimeSpan(17, 0, 0),
            Venue = "XYZ Auditorium A",
            MaxCapacity = 150,
            RegistrationDeadline = eventDate.AddDays(-1)
        };

        var result = validator.Validate(dto);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateEventValidator_ShouldFail_WhenEndTimeBeforeStartTimeOrDeadlineAfterStart()
    {
        var validator = new CreateEventValidator();
        var eventDate = DateTime.UtcNow.Date.AddDays(5);

        var dto = new CreateEventDto
        {
            Title = "Invalid Schedule Event",
            Description = "Testing schedule bounds.",
            CategoryId = Guid.NewGuid(),
            EventDate = eventDate,
            StartTime = new TimeSpan(14, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            Venue = "Room 101",
            MaxCapacity = 25,
            RegistrationDeadline = eventDate.AddDays(1)
        };

        var result = validator.Validate(dto);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEventDto.EndTime));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEventDto.RegistrationDeadline));
    }
}
