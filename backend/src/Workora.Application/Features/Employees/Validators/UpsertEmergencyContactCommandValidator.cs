using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="UpsertEmergencyContactCommand"/>.
/// </summary>
public class UpsertEmergencyContactCommandValidator : AbstractValidator<UpsertEmergencyContactCommand>
{
    /// <summary>
    /// Initializes validation rules for emergency contacts.
    /// </summary>
    public UpsertEmergencyContactCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150).WithMessage(EmployeeMessages.ContactNameIsRequired);
        RuleFor(x => x.Relationship).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.RelationshipIsRequired);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(50).WithMessage(EmployeeMessages.PhoneNumberIsRequired);
    }
}
