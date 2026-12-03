using FluentValidation;
using Workora.Application.Features.Departments.Commands;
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
    public AssignDepartmentHeadCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(DepartmentMessages.ValidIdIsRequired);
    }
}
