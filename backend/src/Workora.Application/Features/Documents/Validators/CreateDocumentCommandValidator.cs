using FluentValidation;
using Workora.Application.Features.Documents.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Documents.Validators;

/// <summary>
/// Validator for <see cref="CreateDocumentCommand"/>.
/// </summary>
public class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    /// <summary>
    /// Initializes validation rules for document registration.
    /// </summary>
    public CreateDocumentCommandValidator()
    {
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(DocumentMessages.ValidCompanyIDIsRequired);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200).WithMessage(DocumentMessages.TitleIsRequired);
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255).WithMessage(DocumentMessages.FileNameIsRequired);
        RuleFor(x => x.FilePath).NotEmpty().MaximumLength(500).WithMessage(DocumentMessages.FilePathIsRequired);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(100).WithMessage(DocumentMessages.ContentTypeIsRequired);
    }
}
