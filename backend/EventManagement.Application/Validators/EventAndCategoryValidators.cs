using EventManagement.Application.DTOs.Categories;
using EventManagement.Application.DTOs.Events;
using FluentValidation;

namespace EventManagement.Application.Validators;

public class CreateEventCategoryValidator : AbstractValidator<CreateEventCategoryDto>
{
    public CreateEventCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(500);
    }
}

public class UpdateEventCategoryValidator : AbstractValidator<UpdateEventCategoryDto>
{
    public UpdateEventCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(500);
    }
}

public class EventWriteModelValidator : AbstractValidator<IEventWriteModel>
{
    public EventWriteModelValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Event title is required.")
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Event description is required.")
            .MaximumLength(4000);

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Event category is required.");

        RuleFor(x => x.Venue)
            .NotEmpty().WithMessage("Venue is required.")
            .MaximumLength(300);

        RuleFor(x => x.ImageUrl)
            .MaximumLength(500)
            .Must(url => string.IsNullOrWhiteSpace(url) || Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("Image URL must be a valid absolute URL.");

        RuleFor(x => x.MaxCapacity)
            .GreaterThan(0).WithMessage("Maximum capacity must be greater than zero.")
            .LessThanOrEqualTo(50000).WithMessage("Maximum capacity cannot exceed 50,000.");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Ticket price cannot be negative.")
            .LessThanOrEqualTo(1000000).WithMessage("Ticket price cannot exceed 1,000,000.");

        RuleFor(x => x.EventDate)
            .Must(d => d.Date >= DateTime.UtcNow.Date)
            .WithMessage("Event date cannot be in the past.");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("End time must be later than start time.");

        RuleFor(x => x.RegistrationDeadline)
            .GreaterThan(_ => DateTime.UtcNow)
            .WithMessage("Registration deadline must be in the future.")
            .LessThanOrEqualTo(x => x.EventDate.Date.Add(x.StartTime))
            .WithMessage("Registration deadline cannot be after the event start time.");
    }
}

public class CreateEventValidator : AbstractValidator<CreateEventDto>
{
    public CreateEventValidator()
    {
        Include(new EventWriteModelValidator());
    }
}

public class UpdateEventValidator : AbstractValidator<UpdateEventDto>
{
    public UpdateEventValidator()
    {
        Include(new EventWriteModelValidator());
    }
}
