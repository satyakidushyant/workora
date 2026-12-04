using FluentValidation;
using Workora.Application.Features.Documents.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Documents.Validators;

/// <summary>Validates <see cref="UploadDocumentCommand"/>.</summary>
public class UploadDocumentCommandValidator : AbstractValidator<UploadDocumentCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UploadDocumentCommandValidator()
    {
        RuleFor(x => x.Title).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage(DocumentMessages.TitleIsRequired)
            .MaximumLength(DocumentLimits.TitleMax).WithMessage(DocumentMessages.TextTooLong);
        RuleFor(x => x.Category).IsInEnum().WithMessage(DocumentMessages.ChooseCategory);
        RuleFor(x => x.ExpiryDate).Must((x, expiry) => !x.IssueDate.HasValue || !expiry.HasValue || expiry.Value >= x.IssueDate.Value)
            .WithMessage(DocumentMessages.ExpiryBeforeIssue);
        RuleFor(x => x.IsShared).Must((x, shared) => !shared || !x.EmployeeId.HasValue).WithMessage(DocumentMessages.OnlyCompanyDocumentsShared);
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
