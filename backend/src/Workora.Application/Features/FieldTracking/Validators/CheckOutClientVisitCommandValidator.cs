using FluentValidation;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FieldTracking.Validators;

/// <summary>
/// Validator for <see cref="CheckOutClientVisitCommand"/>.
/// </summary>
public class CheckOutClientVisitCommandValidator : AbstractValidator<CheckOutClientVisitCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CheckOutClientVisitCommand"/>.
    /// </summary>
    public CheckOutClientVisitCommandValidator()
    {
        RuleFor(x => x.VisitId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidVisitIdIsRequired);
    }
}
