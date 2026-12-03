using FluentValidation;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FieldTracking.Validators;

/// <summary>
/// Validator for <see cref="CheckInClientVisitCommand"/>.
/// </summary>
public class CheckInClientVisitCommandValidator : AbstractValidator<CheckInClientVisitCommand>
{
    /// <summary>
    /// Initializes validation rules.
    /// </summary>
    public CheckInClientVisitCommandValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidEmployeeIdIsRequired);
        RuleFor(x => x.ClientName).NotEmpty().MaximumLength(150).WithMessage(FieldTrackingMessages.ClientNameIsRequired);
        RuleFor(x => x.VisitPurpose).NotEmpty().MaximumLength(250).WithMessage(FieldTrackingMessages.VisitPurposeIsRequired);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300).WithMessage(FieldTrackingMessages.AddressIsRequired);
    }
}
