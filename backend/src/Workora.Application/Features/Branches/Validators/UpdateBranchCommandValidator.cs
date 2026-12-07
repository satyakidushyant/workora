using FluentValidation;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Branches.Validators;

/// <summary>
/// Validator for <see cref="UpdateBranchCommand"/>.
/// </summary>
public class UpdateBranchCommandValidator : AbstractValidator<UpdateBranchCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="UpdateBranchCommand"/>.
    /// </summary>
    public UpdateBranchCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(BranchMessages.ValidBranchIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(BranchMessages.BranchNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(BranchMessages.BranchCodeIsRequired);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(200).WithMessage(BranchMessages.LocationIsRequired);
        RuleFor(x => x.State).Must(ProfessionalTax.IsKnownState).WithMessage(BranchMessages.UnknownState);
    }
}
