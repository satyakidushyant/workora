using FluentValidation;
using Workora.Application.Features.Attendance.Commands;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>
/// Validator for <see cref="CheckOutCommand"/>.
/// </summary>
public class CheckOutCommandValidator : AbstractValidator<CheckOutCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CheckOutCommand"/>.
    /// </summary>
    public CheckOutCommandValidator()
    {
    }
}
