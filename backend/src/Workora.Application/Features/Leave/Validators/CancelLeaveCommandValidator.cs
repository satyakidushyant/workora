using FluentValidation;
using Workora.Application.Features.Leave.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Leave.Validators;

/// <summary>
/// Validator for <see cref="CancelLeaveCommand"/>.
/// </summary>
public class CancelLeaveCommandValidator : AbstractValidator<CancelLeaveCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CancelLeaveCommand"/>.
    /// </summary>
    public CancelLeaveCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage(LeaveMessages.ValidIdIsRequired);
    }
}
