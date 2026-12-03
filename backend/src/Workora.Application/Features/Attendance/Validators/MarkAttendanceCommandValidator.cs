using FluentValidation;
using Workora.Application.Features.Attendance.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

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
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(AttendanceMessages.ChooseEmployee);
        RuleFor(x => x.Status).IsInEnum().WithMessage(AttendanceMessages.ChooseStatus);
        RuleFor(x => x.Remarks).MaximumLength(500);
        RuleFor(x => x.Date)
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            .WithMessage(AttendanceMessages.AttendanceCannotBeMarkedForFuture);

        RuleFor(x => x.CheckInTime)
            .NotNull().When(x => Worked.Contains(x.Status))
            .WithMessage(AttendanceMessages.EnterCheckInTime);
        RuleFor(x => x.CheckInTime)
            .Null().When(x => !Worked.Contains(x.Status))
            .WithMessage(AttendanceMessages.LeaveTimesEmptyForThisStatus);
        RuleFor(x => x.CheckOutTime)
            .Null().When(x => !Worked.Contains(x.Status))
            .WithMessage(AttendanceMessages.LeaveTimesEmptyForThisStatus);
        RuleFor(x => x.CheckInTime)
            .Must((x, t) => Math.Abs(DateOnly.FromDateTime(t!.Value.DateTime).DayNumber - x.Date.DayNumber) <= 1)
            .When(x => x.CheckInTime.HasValue)
            .WithMessage(AttendanceMessages.CheckInMustBeOnAttendance);
        RuleFor(x => x.CheckOutTime)
            .Must((x, t) => t!.Value > x.CheckInTime!.Value)
            .When(x => x.CheckInTime.HasValue && x.CheckOutTime.HasValue)
            .WithMessage(AttendanceMessages.CheckOutMustBeAfterCheck);
        RuleFor(x => x.CheckOutTime)
            .Must((x, t) => (t!.Value - x.CheckInTime!.Value).TotalHours <= 24)
            .When(x => x.CheckInTime.HasValue && x.CheckOutTime.HasValue && x.CheckOutTime > x.CheckInTime)
            .WithMessage(AttendanceMessages.WorkingDayCannotBeLongerThan);
    }
}
