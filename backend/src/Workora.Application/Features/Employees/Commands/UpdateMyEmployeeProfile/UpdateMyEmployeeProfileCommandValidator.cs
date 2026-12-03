using FluentValidation;

using Workora.Application.Features.Employees.DTOs;
namespace Workora.Application.Features.Employees.Commands.UpdateMyEmployeeProfile;

/// <summary>
/// Validator for <see cref="UpdateMyEmployeeProfileCommand"/>.
/// </summary>
public class UpdateMyEmployeeProfileCommandValidator : AbstractValidator<UpdateMyEmployeeProfileCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="UpdateMyEmployeeProfileCommand"/>.
    /// </summary>
    public UpdateMyEmployeeProfileCommandValidator()
    {
        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Phone must be 20 characters or fewer.")
            .Matches(@"^\+?[0-9 ()-]{6,20}$").WithMessage("Enter a valid phone number.")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Address).MaximumLength(500).WithMessage("Address must be 500 characters or fewer.");
    }
}
