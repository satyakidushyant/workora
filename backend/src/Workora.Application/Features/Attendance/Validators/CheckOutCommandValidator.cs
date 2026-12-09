using FluentValidation;
using Workora.Application.Features.Attendance.Commands;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>Checks a check-out's location and selfie.</summary>
public class CheckOutCommandValidator : AbstractValidator<CheckOutCommand>
{
    public CheckOutCommandValidator()
    {
        RuleFor(x => x.Location!).SetValidator(new PunchLocationValidator()).When(x => x.Location != null);
        RuleFor(x => x.Selfie!).SetValidator(new SelfieValidator()).When(x => x.Selfie != null);
    }
}
