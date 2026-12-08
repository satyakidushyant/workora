using FluentValidation;
using Workora.Application.Features.Compliance.Commands;
using Workora.Application.Features.Compliance.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Compliance.Validators;

/// <summary>Checks <see cref="AddMyTaxProofCommand"/>.</summary>
public class AddMyTaxProofCommandValidator : AbstractValidator<AddMyTaxProofCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddMyTaxProofCommandValidator()
    {
        RuleFor(x => x.Section).IsInEnum().WithMessage(ComplianceMessages.TaxProofSectionInvalid);
        RuleFor(x => x.Amount).GreaterThan(0).LessThanOrEqualTo(TaxDeclarationLimits.Other).WithMessage(ComplianceMessages.TaxProofAmountInvalid);
        RuleFor(x => x.Description).MaximumLength(TaxDeclarationLimits.ProofDescriptionMaxLength).WithMessage(ComplianceMessages.TaxProofDescriptionTooLong);
        RuleFor(x => x.File).NotNull().WithMessage(ComplianceMessages.TaxProofFileRequired);
        When(x => x.File != null, () =>
        {
            RuleFor(x => x.File!.Length).GreaterThan(0).WithMessage(ComplianceMessages.TaxProofFileEmpty).OverridePropertyName("File");
            RuleFor(x => x.File!.Length).LessThanOrEqualTo(TaxDeclarationLimits.ProofMaxBytes).WithMessage(ComplianceMessages.TaxProofFileTooLarge)
                .OverridePropertyName("File");
            RuleFor(x => x.File!.FileName).Must(n => TaxDeclarationLimits.ProofExtensions.Contains(Path.GetExtension(n).ToLowerInvariant()))
                .WithMessage(ComplianceMessages.TaxProofFileType).OverridePropertyName("File");
        });
    }
}

/// <summary>Checks <see cref="DeleteMyTaxProofCommand"/>.</summary>
public class DeleteMyTaxProofCommandValidator : AbstractValidator<DeleteMyTaxProofCommand>
{
    /// <summary>Initializes the rules.</summary>
    public DeleteMyTaxProofCommandValidator() => RuleFor(x => x.ProofId).GreaterThan(0);
}

/// <summary>Checks <see cref="ReviewTaxProofCommand"/>.</summary>
public class ReviewTaxProofCommandValidator : AbstractValidator<ReviewTaxProofCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReviewTaxProofCommandValidator()
    {
        RuleFor(x => x.DeclarationId).GreaterThan(0);
        RuleFor(x => x.ProofId).GreaterThan(0);
        RuleFor(x => x.Comments).MaximumLength(TaxDeclarationLimits.ProofCommentsMaxLength).WithMessage(ComplianceMessages.KeepCommentUnder500Characters);
        RuleFor(x => x.Comments).NotEmpty().When(x => !x.Accept).WithMessage(ComplianceMessages.AddCommentExplainingWhatEmployeeNeeds);
    }
}

/// <summary>Checks <see cref="SetTaxProofsClosedCommand"/>.</summary>
public class SetTaxProofsClosedCommandValidator : AbstractValidator<SetTaxProofsClosedCommand>
{
    /// <summary>Initializes the rules.</summary>
    public SetTaxProofsClosedCommandValidator() => RuleFor(x => x.DeclarationId).GreaterThan(0);
}

/// <summary>Checks <see cref="GetTaxProofFileQuery"/>.</summary>
public class GetTaxProofFileQueryValidator : AbstractValidator<GetTaxProofFileQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetTaxProofFileQueryValidator()
    {
        RuleFor(x => x.DeclarationId).GreaterThan(0);
        RuleFor(x => x.ProofId).GreaterThan(0);
    }
}

/// <summary>Checks <see cref="GetMyTaxProofFileQuery"/>.</summary>
public class GetMyTaxProofFileQueryValidator : AbstractValidator<GetMyTaxProofFileQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetMyTaxProofFileQueryValidator() => RuleFor(x => x.ProofId).GreaterThan(0);
}
