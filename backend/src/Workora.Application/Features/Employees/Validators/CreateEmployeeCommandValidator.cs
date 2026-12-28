using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Entities;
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
    /// <param name="ids">Looks the department, designation and branch uuids up.</param>
    public CreateEmployeeCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.FirstNameIsRequired);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).WithMessage(EmployeeMessages.LastNameIsRequired);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage(EmployeeMessages.ValidEmailIsRequired);
        RuleFor(x => x.NationalId).NotEmpty().MaximumLength(50).WithMessage(EmployeeMessages.NationalIDIsRequired);
        RuleFor(x => x.DepartmentId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidDepartmentIDIsRequired)
            .MustAsync(ids.ExistsAsync<Department>).WithMessage(ReferenceMessages.DepartmentNotFound);
        RuleFor(x => x.DesignationId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidDesignationIDIsRequired)
            .MustAsync(ids.ExistsAsync<Designation>).WithMessage(ReferenceMessages.DesignationNotFound);
        RuleFor(x => x.BranchId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidBranchIDIsRequired)
            .MustAsync(ids.ExistsAsync<Branch>).WithMessage(ReferenceMessages.BranchNotFound);
        RuleFor(x => x.DateOfBirth)
            .Must((cmd, dob) => dob <= cmd.HireDate.AddYears(-18))
            .WithMessage(EmployeeMessages.EmployeeMustBeAtLeast18);
        RuleFor(x => x.ManagerId).MustAsync(ids.ExistsAsync<Employee>).WithMessage(ReferenceMessages.EmployeeNotFound);
    }
}
