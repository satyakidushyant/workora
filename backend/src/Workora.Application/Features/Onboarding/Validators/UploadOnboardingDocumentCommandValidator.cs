using FluentValidation;
using Workora.Application.Features.Onboarding.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Onboarding.Validators;

/// <summary>Validates <see cref="UploadOnboardingDocumentCommand"/>.</summary>
public class UploadOnboardingDocumentCommandValidator : AbstractValidator<UploadOnboardingDocumentCommand>
{
    /// <summary>Initializes a new instance of the <see cref="UploadOnboardingDocumentCommandValidator"/> class.</summary>
    public UploadOnboardingDocumentCommandValidator()
    {
        RuleFor(x => x.File).NotNull().WithMessage(OnboardingMessages.FileIsRequired);
        When(x => x.File != null, () =>
        {
            RuleFor(x => x.File!.Length).GreaterThan(0).WithMessage(OnboardingMessages.FileIsEmpty)
                .LessThanOrEqualTo(OnboardingLimits.MaxDocumentBytes).WithMessage(OnboardingMessages.FileTooLarge)
                .OverridePropertyName("File");
            RuleFor(x => x.File!.FileName)
                .Must(n => OnboardingLimits.DocumentTypes.ContainsKey(Path.GetExtension(n).ToLowerInvariant()))
                .WithMessage(OnboardingMessages.FileTypeNotAllowed)
                .OverridePropertyName("File");
        });
    }
}
