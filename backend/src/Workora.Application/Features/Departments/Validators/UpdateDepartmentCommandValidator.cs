using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Departments.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Departments.Validators;

/// <summary>
/// Validator for <see cref="UpdateDepartmentCommand"/>.
/// </summary>
public class UpdateDepartmentCommandValidator : AbstractValidator<UpdateDepartmentCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="UpdateDepartmentCommand"/>.
    /// </summary>
    /// <param name="ids">Looks the parent department uuid up.</param>
    public UpdateDepartmentCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.HeadEmployeeId).MustAsync(ids.ExistsAsync<Employee>).WithMessage(ReferenceMessages.EmployeeNotFound);
        RuleFor(x => x.ParentDepartmentId).MustAsync(ids.ExistsAsync<Department>).WithMessage(ReferenceMessages.DepartmentNotFound);
        RuleFor(x => x.Id).NotEmpty().WithMessage(DepartmentMessages.ValidDepartmentIDIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(DepartmentMessages.DepartmentCodeIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(DepartmentMessages.DepartmentNameIsRequired);
    }
}
