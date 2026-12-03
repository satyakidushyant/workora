using FluentValidation;
using Workora.Application.Features.Departments.Commands;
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
    public UpdateDepartmentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(DepartmentMessages.ValidDepartmentIDIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(DepartmentMessages.DepartmentCodeIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(DepartmentMessages.DepartmentNameIsRequired);
    }
}
