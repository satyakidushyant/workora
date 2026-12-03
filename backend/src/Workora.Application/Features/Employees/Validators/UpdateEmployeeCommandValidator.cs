using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="UpdateEmployeeCommand"/>.
/// </summary>
public class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    /// <summary>
    /// Initializes validation rules for updating an employee.
    /// </summary>
    public UpdateEmployeeCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.FirstNameIsRequired);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.LastNameIsRequired);
    }
}
