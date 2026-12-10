using FluentValidation;
using Workora.Application.Features.Attendance.Commands;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>Validator for <see cref="WithdrawAttendanceCorrectionCommand"/>.</summary>
public sealed class WithdrawAttendanceCorrectionCommandValidator : AbstractValidator<WithdrawAttendanceCorrectionCommand>
{
    /// <summary>Initializes the validation rules.</summary>
    public WithdrawAttendanceCorrectionCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
