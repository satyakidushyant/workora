using FluentValidation;
using Workora.Application.Features.Helpdesk.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Helpdesk.Validators;

/// <summary>
/// Validator for <see cref="ResolveTicketCommand"/>.
/// </summary>
public class ResolveTicketCommandValidator : AbstractValidator<ResolveTicketCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public ResolveTicketCommandValidator()
    {
        RuleFor(x => x.ResolutionNotes).NotEmpty().MaximumLength(2000).WithMessage(HelpdeskMessages.ResolutionNotesAreRequired);
    }
}
