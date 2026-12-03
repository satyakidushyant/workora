using FluentValidation;
using MediatR;
using Workora.Application.Features.Attendance.Commands;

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
        RuleFor(x => x.Punches).NotEmpty().WithMessage("Biometric punch batch cannot be empty.");
    }
}
