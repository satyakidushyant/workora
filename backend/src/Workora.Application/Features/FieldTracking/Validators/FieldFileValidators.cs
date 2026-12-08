using FluentValidation;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FieldTracking.Validators;

/// <summary>Checks <see cref="AddFieldVisitFileCommand"/>.</summary>
public class AddFieldVisitFileCommandValidator : AbstractValidator<AddFieldVisitFileCommand>
{
    /// <summary>Initializes the rules.</summary>
    public AddFieldVisitFileCommandValidator()
    {
        RuleFor(x => x.VisitId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidIdRequired);
        RuleFor(x => x.Kind).IsInEnum().WithMessage(FieldTrackingMessages.FileKindInvalid);
        RuleFor(x => x.File).NotNull().WithMessage(FieldTrackingMessages.FileRequired);
        When(x => x.File != null, () =>
        {
            RuleFor(x => x.File!.Length).GreaterThan(0).WithMessage(FieldTrackingMessages.FileEmpty).OverridePropertyName("File");
            RuleFor(x => x.File!.Length).LessThanOrEqualTo(FieldLimits.SignatureMaxBytes).When(x => x.Kind == FieldVisitFileKind.Signature)
                .WithMessage(FieldTrackingMessages.SignatureTooLarge).OverridePropertyName("File");
            RuleFor(x => x.File!.Length).LessThanOrEqualTo(FieldLimits.PhotoMaxBytes).When(x => x.Kind == FieldVisitFileKind.Photo)
                .WithMessage(FieldTrackingMessages.PhotoTooLarge).OverridePropertyName("File");
            RuleFor(x => x.File!.FileName)
                .Must(n => Path.GetExtension(n).Equals(FieldLimits.SignatureExtension, StringComparison.OrdinalIgnoreCase))
                .When(x => x.Kind == FieldVisitFileKind.Signature).WithMessage(FieldTrackingMessages.SignatureNotPng).OverridePropertyName("File");
            RuleFor(x => x.File!.FileName)
                .Must(n => FieldLimits.PhotoExtensions.Contains(Path.GetExtension(n).ToLowerInvariant()))
                .When(x => x.Kind == FieldVisitFileKind.Photo).WithMessage(FieldTrackingMessages.PhotoNotImage).OverridePropertyName("File");
        });
        RuleFor(x => x.SignedBy).NotEmpty().When(x => x.Kind == FieldVisitFileKind.Signature).WithMessage(FieldTrackingMessages.SignedByRequired)
            .MaximumLength(FieldLimits.SignedByMaxLength).WithMessage(FieldTrackingMessages.SignedByTooLong);
        RuleFor(x => x.Latitude).Must(v => FieldRules.Latitude(v!.Value)).When(x => x.Latitude.HasValue).WithMessage(FieldTrackingMessages.LatitudeInvalid);
        RuleFor(x => x.Longitude).Must(v => FieldRules.Longitude(v!.Value)).When(x => x.Longitude.HasValue).WithMessage(FieldTrackingMessages.LongitudeInvalid);
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue).WithName("latitude").WithMessage(FieldTrackingMessages.LocationIncomplete);
    }
}

/// <summary>Checks <see cref="DeleteFieldVisitFileCommand"/>.</summary>
public class DeleteFieldVisitFileCommandValidator : AbstractValidator<DeleteFieldVisitFileCommand>
{
    /// <summary>Initializes the rules.</summary>
    public DeleteFieldVisitFileCommandValidator()
    {
        RuleFor(x => x.VisitId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidIdRequired);
        RuleFor(x => x.FileId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidIdRequired);
    }
}

/// <summary>Checks <see cref="GetFieldVisitFileQuery"/>.</summary>
public class GetFieldVisitFileQueryValidator : AbstractValidator<GetFieldVisitFileQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetFieldVisitFileQueryValidator()
    {
        RuleFor(x => x.VisitId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidIdRequired);
        RuleFor(x => x.FileId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidIdRequired);
    }
}
