using FluentValidation;
using Workora.Application.Features.Departments.Commands;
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
    public CreateDepartmentCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(DepartmentMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(DepartmentMessages.DepartmentCodeIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(DepartmentMessages.DepartmentNameIsRequired);
    }
}
