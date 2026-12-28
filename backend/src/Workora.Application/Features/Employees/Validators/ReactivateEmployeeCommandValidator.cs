using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Employees.Validators;

/// <summary>
/// Validator for <see cref="ReactivateEmployeeCommand"/>.
/// </summary>
public class ReactivateEmployeeCommandValidator : AbstractValidator<ReactivateEmployeeCommand>
{
    /// <summary>
    /// Initializes validation rules for rehiring an employee.
    /// </summary>
    /// <param name="ids">Looks the department, designation and branch uuids up.</param>
    public ReactivateEmployeeCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(EmployeeMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.DepartmentId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidDepartmentIDIsRequired)
            .MustAsync(ids.ExistsAsync<Department>).WithMessage(ReferenceMessages.DepartmentNotFound);
        RuleFor(x => x.DesignationId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidDesignationIDIsRequired)
            .MustAsync(ids.ExistsAsync<Designation>).WithMessage(ReferenceMessages.DesignationNotFound);
        RuleFor(x => x.BranchId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(EmployeeMessages.ValidBranchIDIsRequired)
            .MustAsync(ids.ExistsAsync<Branch>).WithMessage(ReferenceMessages.BranchNotFound);
        RuleFor(x => x.ManagerId).MustAsync(ids.ExistsAsync<Employee>).WithMessage(ReferenceMessages.EmployeeNotFound);
    }
}
