using FluentValidation;
using Workora.Shared.Constants.Domain;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Branches.Validators;

/// <summary>
/// Validator for <see cref="UpdateBranchCommand"/>.
/// </summary>
public class UpdateBranchCommandValidator : AbstractValidator<UpdateBranchCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="UpdateBranchCommand"/>.
    /// </summary>
    public UpdateBranchCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(BranchMessages.ValidBranchIDIsRequired);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(BranchMessages.BranchNameIsRequired);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(BranchMessages.BranchCodeIsRequired);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(200).WithMessage(BranchMessages.LocationIsRequired);
        RuleFor(x => x.State).Must(ProfessionalTax.IsKnownState).WithMessage(BranchMessages.UnknownState);
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue).WithName("latitude").WithMessage(PunchCaptureMessages.LocationIncomplete);
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m).When(x => x.Latitude.HasValue).WithMessage(PunchCaptureMessages.LatitudeInvalid);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m).When(x => x.Longitude.HasValue).WithMessage(PunchCaptureMessages.LongitudeInvalid);
        RuleFor(x => x.GeofenceRadiusMeters).InclusiveBetween(PunchCaptureLimits.MinRadiusMeters, PunchCaptureLimits.MaxRadiusMeters)
            .When(x => x.GeofenceRadiusMeters.HasValue)
            .WithMessage(string.Format(PunchCaptureMessages.RadiusRangeFormat, PunchCaptureLimits.MinRadiusMeters, PunchCaptureLimits.MaxRadiusMeters));
        RuleFor(x => x.GeofenceRadiusMeters).Null().When(x => !x.Latitude.HasValue).WithMessage(PunchCaptureMessages.RadiusNeedsLocation);
    }
}
