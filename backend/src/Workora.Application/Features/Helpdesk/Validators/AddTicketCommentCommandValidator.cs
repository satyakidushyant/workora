using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>
/// Validator for <see cref="AddTicketCommentCommand"/>.
/// </summary>
public class AddTicketCommentCommandValidator : AbstractValidator<AddTicketCommentCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public AddTicketCommentCommandValidator()
    {
        RuleFor(x => x.TicketId).GreaterThan(0).WithMessage(HelpdeskMessages.ValidTicketIDIsRequired);
        RuleFor(x => x.CommentText).NotEmpty().MaximumLength(2000).WithMessage(HelpdeskMessages.CommentTextIsRequired);
    }
}
