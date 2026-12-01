using EventManagement.Application.DTOs.Reports;
using FluentValidation;

namespace EventManagement.Application.Validators;

public class UpdateAttendanceValidator : AbstractValidator<UpdateAttendanceDto>
{
    public UpdateAttendanceValidator()
    {
        RuleFor(x => x.AttendanceStatus)
            .IsInEnum().WithMessage("Attendance status must be Pending, Present, or Absent.");
    }
}
