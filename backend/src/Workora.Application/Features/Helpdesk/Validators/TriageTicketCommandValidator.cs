using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>Validates <see cref="TriageTicketCommand"/>.</summary>
public class TriageTicketCommandValidator : AbstractValidator<TriageTicketCommand>
{
    /// <summary>Initializes a new instance of the <see cref="TriageTicketCommandValidator"/> class.</summary>
    public TriageTicketCommandValidator()
    {
        RuleFor(x => x.Category).IsInEnum().WithMessage(HelpdeskMessages.ChooseCategory);
        RuleFor(x => x.Priority).IsInEnum().WithMessage(HelpdeskMessages.ChoosePriority);
    }
}
