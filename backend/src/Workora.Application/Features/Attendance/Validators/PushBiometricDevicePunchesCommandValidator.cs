using FluentValidation;
using Workora.Application.Features.Attendance.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="PushBiometricDevicePunchesCommand"/>.
/// </summary>
public class PushBiometricDevicePunchesCommandValidator : AbstractValidator<PushBiometricDevicePunchesCommand>
{
    /// <summary>
    /// Initializes validation rules for PushBiometricDevicePunchesCommand.
    /// </summary>
    public PushBiometricDevicePunchesCommandValidator()
    {
        RuleFor(x => x.Punches).NotEmpty().WithMessage(AttendanceMessages.BiometricPunchBatchCannotBeEmpty);
    }
}
