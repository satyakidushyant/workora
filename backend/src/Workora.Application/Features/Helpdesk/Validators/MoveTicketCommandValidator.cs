using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>Validates <see cref="MoveTicketCommand"/>.</summary>
public class MoveTicketCommandValidator : AbstractValidator<MoveTicketCommand>
{
    /// <summary>Initializes a new instance of the <see cref="MoveTicketCommandValidator"/> class.</summary>
    public MoveTicketCommandValidator()
    {
        RuleFor(x => x.Move).IsInEnum();
        RuleFor(x => x.Comment).Must(c => !string.IsNullOrWhiteSpace(c)).When(x => x.Move == TicketMove.Resolve)
            .WithMessage(HelpdeskMessages.ResolutionIsRequired);
        RuleFor(x => x.Comment).Must(c => !string.IsNullOrWhiteSpace(c)).When(x => x.Move == TicketMove.Reopen)
            .WithMessage(HelpdeskMessages.ReopenReasonIsRequired);
        RuleFor(x => x.Comment).MaximumLength(2000).WithMessage(HelpdeskMessages.TextTooLong);
    }
}
