using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Departments.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Departments.Validators;

/// <summary>
/// Validator for <see cref="CreateDepartmentCommand"/>.
/// </summary>
public class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CreateDepartmentCommand"/>.
    /// </summary>
    /// <param name="ids">Looks the company and parent department uuids up.</param>
    public CreateDepartmentCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.CompanyId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(DepartmentMessages.ValidCompanyIDIsRequired)
            .MustAsync(ids.ExistsAsync<Company>).WithMessage(ReferenceMessages.CompanyNotFound);
        RuleFor(x => x.HeadEmployeeId).MustAsync(ids.ExistsAsync<Employee>).WithMessage(ReferenceMessages.EmployeeNotFound);
        RuleFor(x => x.ParentDepartmentId).MustAsync(ids.ExistsAsync<Department>).WithMessage(ReferenceMessages.DepartmentNotFound);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(DepartmentMessages.DepartmentCodeIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(DepartmentMessages.DepartmentNameIsRequired);
    }
}
