using FluentValidation;
using Workora.Application.Features.Attendance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="RequestAttendanceCorrectionCommand"/>.
/// </summary>
public class RequestAttendanceCorrectionCommandValidator : AbstractValidator<RequestAttendanceCorrectionCommand>
{
    /// <summary>
    /// Initializes validation rules for correction requests.
    /// </summary>
    public RequestAttendanceCorrectionCommandValidator()
    {
        RuleFor(x => x.AttendanceRecordId).GreaterThan(0).WithMessage(AttendanceMessages.ValidAttendanceRecordIDIsRequired);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500).WithMessage(AttendanceMessages.ReasonForCorrectionIsRequired);
        RuleFor(x => x)
            .Must(x => x.RequestedCheckInTime.HasValue || x.RequestedCheckOutTime.HasValue)
            .OverridePropertyName("RequestedCheckInTime")
            .WithMessage(AttendanceMessages.EnterCorrectCheckInOrCheck);
        RuleFor(x => x.RequestedCheckOutTime)
            .Must((x, t) => t!.Value > x.RequestedCheckInTime!.Value)
            .When(x => x.RequestedCheckInTime.HasValue && x.RequestedCheckOutTime.HasValue)
            .WithMessage(AttendanceMessages.CheckOutMustBeAfterCheck);
    }
}
