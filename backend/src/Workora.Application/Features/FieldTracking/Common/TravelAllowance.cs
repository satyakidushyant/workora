using System.Globalization;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>
/// Travel allowance (FR-27.3): the kilometres Workora worked out on the way to each client visit in a month, paid at the company's rate
/// per km. A month can be claimed once it is over, once per person while their claim is not rejected.
/// </summary>
public static class TravelAllowance
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <summary>The first day of the month.</summary>
    public static DateOnly MonthOf(int year, int month) => new(year, month, 1);

    /// <summary>The month's first and last day.</summary>
    public static (DateOnly From, DateOnly To) Range(DateOnly month) => (month, month.AddMonths(1).AddDays(-1));

    /// <summary>"November 2026".</summary>
    public static string Label(DateOnly month) => month.ToString("MMMM yyyy", Invariant);

    /// <summary>The allowance for <paramref name="km"/> at <paramref name="ratePerKm"/>, to the paisa.</summary>
    public static decimal Amount(decimal km, decimal ratePerKm) => Math.Round(km * ratePerKm, 2, MidpointRounding.AwayFromZero);

    /// <summary>Kilometres to the visits, to 0.1 km.</summary>
    public static decimal Km(IEnumerable<FieldVisit> visits) => Math.Round(visits.Sum(v => v.DistanceTraveledKm), 1, MidpointRounding.AwayFromZero);

    /// <summary>Why the month cannot be claimed yet or at all, or null when it can.</summary>
    public static string? WhyNot(DateOnly month, DateOnly today, decimal ratePerKm, decimal km, ExpenseClaim? claim)
    {
        if (ratePerKm <= 0) return FieldTrackingMessages.TravelAllowanceOff;
        if (month >= new DateOnly(today.Year, today.Month, 1)) return FieldTrackingMessages.TravelMonthNotOver;
        if (claim != null) return FieldTrackingMessages.TravelAlreadyClaimed;
        if (km <= 0) return FieldTrackingMessages.TravelNothingToClaim;
        return null;
    }

    /// <summary>The claim's description: "Travel allowance for November 2026: 123.4 km on 12 visits at 8.00 per km".</summary>
    public static string Description(DateOnly month, decimal km, int visits, decimal ratePerKm) =>
        string.Format(Invariant, FieldTrackingMessages.TravelClaimDescriptionFormat, Label(month), km, visits, ratePerKm);

    /// <summary>The claim's state in words, for the Excel file.</summary>
    public static string ClaimLabel(ExpenseStatus status) => status switch
    {
        ExpenseStatus.ManagerApproved => FieldTrackingMessages.TravelClaimManagerApproved,
        ExpenseStatus.FinanceApproved => FieldTrackingMessages.TravelClaimFinanceApproved,
        ExpenseStatus.Reimbursed => FieldTrackingMessages.TravelClaimReimbursed,
        ExpenseStatus.Rejected or ExpenseStatus.Withdrawn => FieldTrackingMessages.TravelClaimRejected,
        _ => FieldTrackingMessages.TravelClaimSubmitted,
    };

    /// <summary>The claim that stands for a month: the newest that is not rejected, else the newest rejected one.</summary>
    public static ExpenseClaim? Standing(IEnumerable<ExpenseClaim> claims) =>
        claims.OrderBy(c => c.IsClosedUnpaid).ThenByDescending(c => c.Id).FirstOrDefault();
}
