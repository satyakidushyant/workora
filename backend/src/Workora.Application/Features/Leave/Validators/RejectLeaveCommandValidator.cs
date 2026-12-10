using FluentValidation;
using Workora.Application.Features.Leave.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>
/// Validator for <see cref="RejectLeaveCommand"/>.
/// </summary>
public class RejectLeaveCommandValidator : AbstractValidator<RejectLeaveCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="RejectLeaveCommand"/>.
    /// </summary>
    public RejectLeaveCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(LeaveMessages.ValidIdIsRequired);

        // FR-APPR.2: a rejection at any level carries a comment.
        RuleFor(x => x.Comments).NotEmpty().WithMessage(LeaveMessages.GiveRejectionReason)
            .MaximumLength(500).WithMessage(LeaveMessages.ReasonMustBe500CharactersOr);
    }
}
