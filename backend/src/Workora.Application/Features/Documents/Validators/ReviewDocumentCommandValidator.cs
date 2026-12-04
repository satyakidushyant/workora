using FluentValidation;
using Workora.Application.Features.Documents.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Documents.Validators;

/// <summary>Validates <see cref="ReviewDocumentCommand"/>: sending back needs a reason.</summary>
public class ReviewDocumentCommandValidator : AbstractValidator<ReviewDocumentCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ReviewDocumentCommandValidator()
    {
        RuleFor(x => x.Reason).Must((x, r) => x.Verify || !string.IsNullOrWhiteSpace(r)).WithMessage(DocumentMessages.ReasonIsRequired)
            .MaximumLength(DocumentLimits.ReasonMax).WithMessage(DocumentMessages.TextTooLong);
    }
}
