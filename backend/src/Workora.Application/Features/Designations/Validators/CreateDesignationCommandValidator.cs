using FluentValidation;
using Workora.Application.Features.Designations.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Designations.Validators;

/// <summary>
/// Validator for <see cref="CreateDesignationCommand"/>.
/// </summary>
public class CreateDesignationCommandValidator : AbstractValidator<CreateDesignationCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CreateDesignationCommand"/>.
    /// </summary>
    public CreateDesignationCommandValidator()
    {
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(DesignationMessages.ValidDepartmentIDIsRequired);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).WithMessage(DesignationMessages.TitleIsRequired);
        RuleFor(x => x.Level).GreaterThan(0).WithMessage(DesignationMessages.LevelMustBeGreaterThan0);
    }
}
