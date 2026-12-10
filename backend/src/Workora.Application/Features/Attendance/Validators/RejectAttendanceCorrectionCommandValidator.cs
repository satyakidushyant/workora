using FluentValidation;
using Workora.Application.Features.Attendance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="RejectAttendanceCorrectionCommand"/>.
/// </summary>
public class RejectAttendanceCorrectionCommandValidator : AbstractValidator<RejectAttendanceCorrectionCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="RejectAttendanceCorrectionCommand"/>.
    /// </summary>
    public RejectAttendanceCorrectionCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(AttendanceMessages.ValidIdIsRequired);
        // FR-APPR.2: a rejection at any level carries a comment.
        RuleFor(x => x.Remarks).NotEmpty().WithMessage(AttendanceMessages.GiveRejectionReason)
            .MaximumLength(500).WithMessage(AttendanceMessages.RemarksTooLong);
    }
}
