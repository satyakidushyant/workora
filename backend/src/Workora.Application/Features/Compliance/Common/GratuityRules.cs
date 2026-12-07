namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Gratuity under the Payment of Gratuity Act (FR-29.7): 15 days' basic (monthly basic x 15 / 26) for each counted
/// year of service, a part year of more than six months counting as a full one, capped at 20,00,000; payable on
/// leaving once five years are completed.
/// </summary>
public static class GratuityRules
{
    /// <summary>The most gratuity payable.</summary>
    public const decimal Ceiling = 2_000_000m;

    /// <summary>The completed years of service after which gratuity is payable.</summary>
    public const int QualifyingYears = 5;

    /// <summary>Service in completed years and months, and the years the amount counts.</summary>
    public sealed record Service(int Years, int Months, int CountedYears);

    /// <summary>Service from the hire date to a date.</summary>
    public static Service ServiceOn(DateOnly hireDate, DateOnly asOf)
    {
        if (asOf < hireDate)
        {
            return new Service(0, 0, 0);
        }

        var months = (asOf.Year - hireDate.Year) * 12 + asOf.Month - hireDate.Month;
        if (hireDate.AddMonths(months) > asOf)
        {
            months--;
        }

        var extraDays = asOf.DayNumber - hireDate.AddMonths(months).DayNumber;
        var years = months / 12;
        var rest = months % 12;
        var counted = years + (rest > 6 || (rest == 6 && extraDays > 0) ? 1 : 0);
        return new Service(years, rest, counted);
    }

    /// <summary>The gratuity for a monthly basic and counted years, in whole rupees, within the ceiling.</summary>
    public static decimal Amount(decimal monthlyBasic, int countedYears) =>
        Math.Min(Ceiling, Math.Round(monthlyBasic * 15m / 26m * countedYears, 0, MidpointRounding.AwayFromZero));

    /// <summary>True once the qualifying years are completed.</summary>
    public static bool IsPayable(Service service) => service.Years >= QualifyingYears;
}
