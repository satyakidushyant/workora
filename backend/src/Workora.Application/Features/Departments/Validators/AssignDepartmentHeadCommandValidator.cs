using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Departments.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Departments.Validators;

/// <summary>
/// Validator for <see cref="AssignDepartmentHeadCommand"/>.
/// </summary>
public class AssignDepartmentHeadCommandValidator : AbstractValidator<AssignDepartmentHeadCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="AssignDepartmentHeadCommand"/>.
    /// </summary>
    public AssignDepartmentHeadCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(DepartmentMessages.ValidIdIsRequired);
        RuleFor(x => x.HeadEmployeeId).MustAsync(ids.ExistsAsync<Employee>).WithMessage(ReferenceMessages.EmployeeNotFound);
    }
}
