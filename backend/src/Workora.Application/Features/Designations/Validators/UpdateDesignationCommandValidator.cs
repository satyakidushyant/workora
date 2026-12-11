using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Designations.Commands;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Designations.Validators;

/// <summary>
/// Validator for <see cref="UpdateDesignationCommand"/>.
/// </summary>
public class UpdateDesignationCommandValidator : AbstractValidator<UpdateDesignationCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="UpdateDesignationCommand"/>.
    /// </summary>
    /// <param name="ids">Looks the department uuid up.</param>
    public UpdateDesignationCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(DesignationMessages.ValidDesignationIDIsRequired);
        RuleFor(x => x.DepartmentId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(DesignationMessages.ValidDepartmentIDIsRequired)
            .MustAsync(ids.ExistsAsync<Department>).WithMessage(ReferenceMessages.DepartmentNotFound);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).WithMessage(DesignationMessages.TitleIsRequired);
        RuleFor(x => x.Level).GreaterThan(0).WithMessage(DesignationMessages.LevelMustBeGreaterThan0);
    }
}
