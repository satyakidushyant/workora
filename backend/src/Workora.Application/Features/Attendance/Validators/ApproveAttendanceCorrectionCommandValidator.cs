using FluentValidation;
using Workora.Application.Features.Attendance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="ApproveAttendanceCorrectionCommand"/>.
/// </summary>
public class ApproveAttendanceCorrectionCommandValidator : AbstractValidator<ApproveAttendanceCorrectionCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="ApproveAttendanceCorrectionCommand"/>.
    /// </summary>
    public ApproveAttendanceCorrectionCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(AttendanceMessages.ValidIdIsRequired);
        RuleFor(x => x.Remarks).MaximumLength(500).WithMessage(AttendanceMessages.RemarksTooLong);
    }
}
