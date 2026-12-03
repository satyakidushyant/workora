using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>Validates <see cref="AddTicketCommentCommand"/>.</summary>
public class AddTicketCommentCommandValidator : AbstractValidator<AddTicketCommentCommand>
{
    /// <summary>Initializes a new instance of the <see cref="AddTicketCommentCommandValidator"/> class.</summary>
    public AddTicketCommentCommandValidator()
    {
        RuleFor(x => x.Body).Must(b => !string.IsNullOrWhiteSpace(b)).WithMessage(HelpdeskMessages.TextIsRequired)
            .MaximumLength(2000).WithMessage(HelpdeskMessages.TextTooLong);
    }
}
