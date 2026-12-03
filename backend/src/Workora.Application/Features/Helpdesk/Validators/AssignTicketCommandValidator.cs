using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>
/// Validator for <see cref="AssignTicketCommand"/>.
/// </summary>
public class AssignTicketCommandValidator : AbstractValidator<AssignTicketCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="AssignTicketCommand"/>.
    /// </summary>
    public AssignTicketCommandValidator()
    {
        RuleFor(x => x.TicketId).GreaterThan(0).WithMessage(HelpdeskMessages.ValidTicketIdIsRequired);
        RuleFor(x => x.AssignedToEmployeeId).GreaterThan(0).WithMessage(HelpdeskMessages.ValidAssignedToEmployeeIdIsRequired);
    }
}
