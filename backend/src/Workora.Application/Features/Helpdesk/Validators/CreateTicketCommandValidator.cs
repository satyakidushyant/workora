using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>
/// Validator for <see cref="CreateTicketCommand"/>.
/// </summary>
public class CreateTicketCommandValidator : AbstractValidator<CreateTicketCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public CreateTicketCommandValidator()
    {
        RuleFor(x => x.RaisedByEmployeeId).GreaterThan(0).WithMessage(HelpdeskMessages.ValidEmployeeIDIsRequired);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200).WithMessage(HelpdeskMessages.SubjectIsRequired);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000).WithMessage(HelpdeskMessages.DescriptionIsRequired);
    }
}
