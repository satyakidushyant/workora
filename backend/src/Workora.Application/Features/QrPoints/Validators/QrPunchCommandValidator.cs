using FluentValidation;
using Workora.Application.Features.Attendance.Validators;
using Workora.Application.Features.QrPoints.Commands;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.QrPoints.Validators;

/// <summary>Validates <see cref="QrPunchCommand"/>: the code, and the location and selfie as for a web check-in.</summary>
public class QrPunchCommandValidator : AbstractValidator<QrPunchCommand>
{
    /// <summary>Initializes a new instance of the <see cref="QrPunchCommandValidator"/> class.</summary>
    public QrPunchCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage(QrPointMessages.CodeRequired)
            .MaximumLength(QrPointLimits.CodeMaxLength).WithMessage(string.Format(QrPointMessages.CodeTooLongFormat, QrPointLimits.CodeMaxLength));
        RuleFor(x => x.Location!).SetValidator(new PunchLocationValidator()).When(x => x.Location != null);
        RuleFor(x => x.Selfie!).SetValidator(new SelfieValidator()).When(x => x.Selfie != null);
    }
}
