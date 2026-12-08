using FluentValidation;
using Workora.Application.Features.FieldTracking.Commands;
using Workora.Application.Features.FieldTracking.Queries;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FieldTracking.Validators;

/// <summary>Shared rules for a year and month.</summary>
internal static class TravelMonthRules
{
    public static void Apply<T>(AbstractValidator<T> v, Func<T, int> year, Func<T, int> month)
    {
        v.RuleFor(x => year(x)).InclusiveBetween(FieldLimits.MinTravelYear, FieldLimits.MaxTravelYear).WithName("year")
            .WithMessage(FieldTrackingMessages.TravelMonthInvalid);
        v.RuleFor(x => month(x)).InclusiveBetween(1, 12).WithName("month").WithMessage(FieldTrackingMessages.TravelMonthInvalid);
    }
}

/// <summary>Checks <see cref="GetTravelAllowanceReportQuery"/>.</summary>
public class GetTravelAllowanceReportQueryValidator : AbstractValidator<GetTravelAllowanceReportQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetTravelAllowanceReportQueryValidator() => TravelMonthRules.Apply(this, x => x.Year, x => x.Month);
}

/// <summary>Checks <see cref="ExportTravelAllowanceQuery"/>.</summary>
public class ExportTravelAllowanceQueryValidator : AbstractValidator<ExportTravelAllowanceQuery>
{
    /// <summary>Initializes the rules.</summary>
    public ExportTravelAllowanceQueryValidator() => TravelMonthRules.Apply(this, x => x.Year, x => x.Month);
}

/// <summary>Checks <see cref="GetMyTravelAllowanceQuery"/>.</summary>
public class GetMyTravelAllowanceQueryValidator : AbstractValidator<GetMyTravelAllowanceQuery>
{
    /// <summary>Initializes the rules.</summary>
    public GetMyTravelAllowanceQueryValidator() => TravelMonthRules.Apply(this, x => x.Year, x => x.Month);
}

/// <summary>Checks <see cref="ClaimMyTravelAllowanceCommand"/>.</summary>
public class ClaimMyTravelAllowanceCommandValidator : AbstractValidator<ClaimMyTravelAllowanceCommand>
{
    /// <summary>Initializes the rules.</summary>
    public ClaimMyTravelAllowanceCommandValidator() => TravelMonthRules.Apply(this, x => x.Year, x => x.Month);
}
