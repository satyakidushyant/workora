using FluentValidation;
using Workora.Application.Features.Documents.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Documents.Validators;

/// <summary>Validates <see cref="UpdateDocumentCommand"/>.</summary>
public class UpdateDocumentCommandValidator : AbstractValidator<UpdateDocumentCommand>
{
    /// <summary>Initializes the rules.</summary>
    public UpdateDocumentCommandValidator()
    {
        RuleFor(x => x.Title).Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage(DocumentMessages.TitleIsRequired)
            .MaximumLength(DocumentLimits.TitleMax).WithMessage(DocumentMessages.TextTooLong);
        RuleFor(x => x.Category).IsInEnum().WithMessage(DocumentMessages.ChooseCategory);
        RuleFor(x => x.ExpiryDate).Must((x, expiry) => !x.IssueDate.HasValue || !expiry.HasValue || expiry.Value >= x.IssueDate.Value)
            .WithMessage(DocumentMessages.ExpiryBeforeIssue);
    }
}
