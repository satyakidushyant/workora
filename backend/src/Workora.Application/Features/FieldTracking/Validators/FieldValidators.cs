using FluentValidation;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FieldTracking.Validators;

/// <summary>Location rules shared by the field validators.</summary>
internal static class FieldRules
{
    public static bool Latitude(decimal v) => v is >= -90 and <= 90;

    public static bool Longitude(decimal v) => v is >= -180 and <= 180;

    public static bool Accuracy(decimal? v) => v is null or (>= 0 and <= 100000);
}

/// <summary>Checks <see cref="CheckInCommand"/>.</summary>
public class CheckInCommandValidator : AbstractValidator<CheckInCommand>
{
    /// <summary>Initializes the rules.</summary>
    public CheckInCommandValidator()
    {
        RuleFor(x => x.ClientName).NotEmpty().WithMessage(FieldTrackingMessages.ClientNameRequired)
            .MaximumLength(FieldLimits.ClientNameMaxLength).WithMessage(FieldTrackingMessages.ClientNameTooLong);
        RuleFor(x => x.Purpose).NotEmpty().WithMessage(FieldTrackingMessages.PurposeRequired)
            .MaximumLength(FieldLimits.PurposeMaxLength).WithMessage(FieldTrackingMessages.PurposeTooLong);
        RuleFor(x => x.Address).MaximumLength(FieldLimits.AddressMaxLength).WithMessage(FieldTrackingMessages.AddressTooLong);
        RuleFor(x => x.Latitude).Must(FieldRules.Latitude).WithMessage(FieldTrackingMessages.LatitudeInvalid);
        RuleFor(x => x.Longitude).Must(FieldRules.Longitude).WithMessage(FieldTrackingMessages.LongitudeInvalid);
        RuleFor(x => x.AccuracyMeters).Must(FieldRules.Accuracy).WithMessage(FieldTrackingMessages.AccuracyInvalid);
    }
}

/// <summary>Checks <see cref="CheckOutCommand"/>.</summary>
public class CheckOutCommandValidator : AbstractValidator<CheckOutCommand>
{
    /// <summary>Initializes the rules.</summary>
    public CheckOutCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidIdRequired);
        RuleFor(x => x.Notes).MaximumLength(FieldLimits.NotesMaxLength).WithMessage(FieldTrackingMessages.NotesTooLong);
        RuleFor(x => x.Latitude).Must(v => FieldRules.Latitude(v!.Value)).When(x => x.Latitude.HasValue).WithMessage(FieldTrackingMessages.LatitudeInvalid);
        RuleFor(x => x.Longitude).Must(v => FieldRules.Longitude(v!.Value)).When(x => x.Longitude.HasValue).WithMessage(FieldTrackingMessages.LongitudeInvalid);
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue).WithName("latitude").WithMessage(FieldTrackingMessages.LocationIncomplete);
    }
}

/// <summary>Checks one <see cref="FieldPingInput"/>.</summary>
public class FieldPingInputValidator : AbstractValidator<FieldPingInput>
{
    /// <summary>Initializes the rules.</summary>
    public FieldPingInputValidator()
    {
        RuleFor(x => x.Latitude).Must(FieldRules.Latitude).WithMessage(FieldTrackingMessages.LatitudeInvalid);
        RuleFor(x => x.Longitude).Must(FieldRules.Longitude).WithMessage(FieldTrackingMessages.LongitudeInvalid);
        RuleFor(x => x.AccuracyMeters).Must(FieldRules.Accuracy).WithMessage(FieldTrackingMessages.AccuracyInvalid);
        RuleFor(x => x.BatteryPercentage).InclusiveBetween(0, 100).When(x => x.BatteryPercentage.HasValue).WithMessage(FieldTrackingMessages.BatteryInvalid);
    }
}

/// <summary>Checks <see cref="RecordPingsCommand"/>.</summary>
public class RecordPingsCommandValidator : AbstractValidator<RecordPingsCommand>
{
    /// <summary>Initializes the rules.</summary>
    public RecordPingsCommandValidator()
    {
        RuleFor(x => x.Pings).NotEmpty().WithMessage(FieldTrackingMessages.PingsRequired)
            .Must(p => p == null || p.Count <= FieldLimits.MaxPingBatch).WithMessage(FieldTrackingMessages.PingsTooMany);
        RuleForEach(x => x.Pings).SetValidator(new FieldPingInputValidator());
    }
}

/// <summary>Checks <see cref="GetFieldDayQuery"/>.</summary>
public class GetFieldDayQueryValidator : AbstractValidator<GetFieldDayQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetFieldDayQueryValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(FieldTrackingMessages.ValidIdRequired);
    }
}

/// <summary>Checks <see cref="GetFieldVisitsQuery"/>.</summary>
public class GetFieldVisitsQueryValidator : AbstractValidator<GetFieldVisitsQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetFieldVisitsQueryValidator()
    {
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).WithMessage(FieldTrackingMessages.RangeInvalid);
        RuleFor(x => x.To).Must((q, to) => to.DayNumber - q.From.DayNumber < FieldLimits.MaxRangeDays).When(q => q.To >= q.From)
            .WithMessage(FieldTrackingMessages.RangeTooLong);
        RuleFor(x => x.EmployeeId).GreaterThan(0).When(x => x.EmployeeId.HasValue).WithMessage(FieldTrackingMessages.ValidIdRequired);
        RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(FieldTrackingMessages.PageInvalid);
        RuleFor(x => x.PageSize).InclusiveBetween(1, FieldLimits.MaxPageSize).WithMessage(FieldTrackingMessages.PageInvalid);
    }
}
