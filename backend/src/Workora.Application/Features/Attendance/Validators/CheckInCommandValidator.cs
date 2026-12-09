using FluentValidation;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.Commands;
using Workora.Application.Features.Attendance.Common;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Attendance.Validators;

/// <summary>Checks a location sent with a punch.</summary>
public class PunchLocationValidator : AbstractValidator<PunchLocation>
{
    public PunchLocationValidator()
    {
        RuleFor(x => x).Must(x => x.Latitude.HasValue && x.Longitude.HasValue).WithName("latitude").WithMessage(PunchCaptureMessages.LocationIncomplete);
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m).When(x => x.Latitude.HasValue).WithMessage(PunchCaptureMessages.LatitudeInvalid);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m).When(x => x.Longitude.HasValue).WithMessage(PunchCaptureMessages.LongitudeInvalid);
        RuleFor(x => x.Accuracy).GreaterThanOrEqualTo(0m).When(x => x.Accuracy.HasValue).WithMessage(PunchCaptureMessages.AccuracyInvalid);
    }
}

/// <summary>Checks a selfie sent with a punch.</summary>
public class SelfieValidator : AbstractValidator<UploadedFile>
{
    public SelfieValidator()
    {
        RuleFor(x => x.Length).GreaterThan(0).WithMessage(PunchCaptureMessages.SelfieEmpty).OverridePropertyName("Selfie");
        RuleFor(x => x.Length).LessThanOrEqualTo(PunchCaptureLimits.SelfieMaxBytes).WithMessage(PunchCaptureMessages.SelfieTooLarge).OverridePropertyName("Selfie");
        RuleFor(x => x.FileName).Must(n => PunchCaptureLimits.SelfieExtensions.Contains(Path.GetExtension(n ?? string.Empty).ToLowerInvariant()))
            .WithMessage(PunchCaptureMessages.SelfieNotImage).OverridePropertyName("Selfie");
    }
}

/// <summary>Checks a check-in's location and selfie.</summary>
public class CheckInCommandValidator : AbstractValidator<CheckInCommand>
{
    public CheckInCommandValidator()
    {
        RuleFor(x => x.Location!).SetValidator(new PunchLocationValidator()).When(x => x.Location != null);
        RuleFor(x => x.Selfie!).SetValidator(new SelfieValidator()).When(x => x.Selfie != null);
    }
}
