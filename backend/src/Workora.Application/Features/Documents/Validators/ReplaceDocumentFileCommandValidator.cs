using FluentValidation;
using Workora.Application.Features.Documents.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Documents.Validators;

/// <summary>Validates <see cref="ReplaceDocumentFileCommand"/>.</summary>
public class ReplaceDocumentFileCommandValidator : AbstractValidator<ReplaceDocumentFileCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReplaceDocumentFileCommandValidator()
    {
        RuleFor(x => x.File).NotNull().WithMessage(DocumentMessages.FileIsRequired);
        When(x => x.File != null, () =>
        {
            RuleFor(x => x.File!.Length).GreaterThan(0).WithMessage(DocumentMessages.FileIsEmpty)
                .LessThanOrEqualTo(DocumentLimits.MaxFileBytes).WithMessage(DocumentMessages.FileTooLarge)
                .OverridePropertyName("File");
            RuleFor(x => x.File!.FileName)
                .Must(n => DocumentLimits.FileTypes.ContainsKey(Path.GetExtension(n).ToLowerInvariant()))
                .WithMessage(DocumentMessages.FileTypeNotAllowed)
                .OverridePropertyName("File");
        });
    }
}
