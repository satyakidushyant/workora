using FluentValidation;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Branches.Commands;
using Workora.Application.Features.Payroll.Common;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Branches.Validators;

/// <summary>
/// Validator for <see cref="CreateBranchCommand"/>.
/// </summary>
public class CreateBranchCommandValidator : AbstractValidator<CreateBranchCommand>
{
    /// <summary>
    /// Initializes validation rules for <see cref="CreateBranchCommand"/>.
    /// </summary>
    /// <param name="ids">Looks the company uuid up.</param>
    public CreateBranchCommandValidator(IEntityIdResolver ids)
    {
        RuleFor(x => x.CompanyId).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(BranchMessages.ValidCompanyIDIsRequired)
            .MustAsync(ids.ExistsAsync<Company>).WithMessage(ReferenceMessages.CompanyNotFound);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage(BranchMessages.BranchNameIsRequiredAndCannot);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithMessage(BranchMessages.BranchCodeIsRequiredAndCannot);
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
