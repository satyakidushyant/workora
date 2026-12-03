using FluentValidation;
using Workora.Application.Features.Attendance.Commands;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="CheckInCommand"/>.
/// </summary>
public class CheckInCommandValidator : AbstractValidator<CheckInCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CheckInCommand"/>.
    /// </summary>
    public CheckInCommandValidator()
    {
    }
}
