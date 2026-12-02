using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Events;

public class EventDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Venue { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public Guid OrganiserId { get; set; }
    public string OrganiserName { get; set; } = string.Empty;
    public int MaxCapacity { get; set; }
    public decimal Price { get; set; }
    public int CurrentRegistrationCount { get; set; }
    public int AvailableSeats => Math.Max(0, MaxCapacity - CurrentRegistrationCount);
    public int WaitlistCount { get; set; }
    public DateTime RegistrationDeadline { get; set; }
    public EventStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public bool IsRegistrationOpen =>
        Status == EventStatus.Published && DateTime.UtcNow <= RegistrationDeadline;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public interface IEventWriteModel
{
    string Title { get; }
    string Description { get; }
    Guid CategoryId { get; }
    DateTime EventDate { get; }
    TimeSpan StartTime { get; }
    TimeSpan EndTime { get; }
    string Venue { get; }
    string? ImageUrl { get; }
    int MaxCapacity { get; }
    decimal Price { get; }
    DateTime RegistrationDeadline { get; }
}

public class CreateEventDto : IEventWriteModel
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Venue { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int MaxCapacity { get; set; }
    public decimal Price { get; set; }
    public DateTime RegistrationDeadline { get; set; }
    public bool PublishImmediately { get; set; }
}

public class UpdateEventDto : IEventWriteModel
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string Venue { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int MaxCapacity { get; set; }
    public decimal Price { get; set; }
    public DateTime RegistrationDeadline { get; set; }
}

public class EventFilterQueryDto
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public EventStatus? Status { get; set; }
    public string? Timeframe { get; set; } // "upcoming", "completed", "all"
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public Guid? OrganiserId { get; set; }
    public bool MyEventsOnly { get; set; }
    public bool? HasAvailableSeats { get; set; }
    public string? SortBy { get; set; } // "date", "title", "capacity", "registrations", "createdAt"
    public string? SortDirection { get; set; } // "asc", "desc"
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class CancelEventDto
{
    public string? Reason { get; set; }
}
