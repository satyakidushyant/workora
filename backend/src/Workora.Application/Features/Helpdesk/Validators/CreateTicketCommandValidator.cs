using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>Validates <see cref="CreateTicketCommand"/>.</summary>
public class CreateTicketCommandValidator : AbstractValidator<CreateTicketCommand>
{
    /// <summary>Initializes a new instance of the <see cref="CreateTicketCommandValidator"/> class.</summary>
    public CreateTicketCommandValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().WithMessage(HelpdeskMessages.SubjectIsRequired)
            .MaximumLength(200).WithMessage(HelpdeskMessages.SubjectTooLong);
        RuleFor(x => x.Description).NotEmpty().WithMessage(HelpdeskMessages.DescriptionIsRequired)
            .MaximumLength(2000).WithMessage(HelpdeskMessages.DescriptionTooLong);
        RuleFor(x => x.Category).IsInEnum().WithMessage(HelpdeskMessages.ChooseCategory);
        RuleFor(x => x.Priority).IsInEnum().WithMessage(HelpdeskMessages.ChoosePriority);
    }
}
