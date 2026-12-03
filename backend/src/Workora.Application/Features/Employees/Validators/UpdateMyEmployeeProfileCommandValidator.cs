using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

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
            .MaximumLength(20).WithMessage(EmployeeMessages.PhoneMustBe20CharactersOr)
            .Matches(@"^\+?[0-9 ()-]{6,20}$").WithMessage(EmployeeMessages.EnterValidPhoneNumber)
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Address).MaximumLength(500).WithMessage(EmployeeMessages.AddressMustBe500CharactersOr);
    }
}
