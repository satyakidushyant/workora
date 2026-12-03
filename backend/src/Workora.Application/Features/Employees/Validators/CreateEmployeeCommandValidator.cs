using FluentValidation;
using Workora.Application.Features.Employees.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="CreateEmployeeCommand"/>.
/// </summary>
public class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    /// <summary>
    /// Initializes validation rules for onboarding an employee.
    /// </summary>
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.FirstNameIsRequired);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.LastNameIsRequired);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage(EmployeeMessages.ValidEmailIsRequired);
        RuleFor(x => x.NationalId).NotEmpty().MaximumLength(50).WithMessage(EmployeeMessages.NationalIDIsRequired);
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(EmployeeMessages.ValidDepartmentIDIsRequired);
        RuleFor(x => x.DesignationId).GreaterThan(0).WithMessage(EmployeeMessages.ValidDesignationIDIsRequired);
        RuleFor(x => x.BranchId).GreaterThan(0).WithMessage(EmployeeMessages.ValidBranchIDIsRequired);
        RuleFor(x => x.DateOfBirth)
            .Must((cmd, dob) => dob <= cmd.HireDate.AddYears(-18))
            .WithMessage(EmployeeMessages.EmployeeMustBeAtLeast18);
    }
}
