using FluentValidation;
using Workora.Application.Features.Attendance.Commands;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="MarkAttendanceCommand"/>.
/// </summary>
public class MarkAttendanceCommandValidator : AbstractValidator<MarkAttendanceCommand>
{
    private static readonly AttendanceStatus[] Worked = [AttendanceStatus.Present, AttendanceStatus.Late, AttendanceStatus.HalfDay];

    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public MarkAttendanceCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose an employee.");
        RuleFor(x => x.Status).IsInEnum().WithMessage("Choose a status.");
        RuleFor(x => x.Remarks).MaximumLength(500);
        RuleFor(x => x.Date)
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            .WithMessage("Attendance cannot be marked for a future day.");

        RuleFor(x => x.CheckInTime)
            .NotNull().When(x => Worked.Contains(x.Status))
            .WithMessage("Enter the check-in time.");
        RuleFor(x => x.CheckInTime)
            .Null().When(x => !Worked.Contains(x.Status))
            .WithMessage("Leave the times empty for this status.");
        RuleFor(x => x.CheckOutTime)
            .Null().When(x => !Worked.Contains(x.Status))
            .WithMessage("Leave the times empty for this status.");
        RuleFor(x => x.CheckInTime)
            .Must((x, t) => Math.Abs(DateOnly.FromDateTime(t!.Value.DateTime).DayNumber - x.Date.DayNumber) <= 1)
            .When(x => x.CheckInTime.HasValue)
            .WithMessage("The check-in must be on the attendance day.");
        RuleFor(x => x.CheckOutTime)
            .Must((x, t) => t!.Value > x.CheckInTime!.Value)
            .When(x => x.CheckInTime.HasValue && x.CheckOutTime.HasValue)
            .WithMessage("Check-out must be after check-in.");
        RuleFor(x => x.CheckOutTime)
            .Must((x, t) => (t!.Value - x.CheckInTime!.Value).TotalHours <= 24)
            .When(x => x.CheckInTime.HasValue && x.CheckOutTime.HasValue && x.CheckOutTime > x.CheckInTime)
            .WithMessage("A working day cannot be longer than 24 hours.");
    }
}
