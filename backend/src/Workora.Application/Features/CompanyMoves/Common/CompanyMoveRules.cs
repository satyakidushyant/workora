using System.Globalization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.CompanyMoves.Common;

/// <summary>The rules of a company move that need no database.</summary>
public static class CompanyMoveRules
{
    /// <summary>A date as words, e.g. 1 Apr 2026.</summary>
    public static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>A period (year * 12 + month - 1) as words, e.g. March 2026.</summary>
    public static string MonthName(int period) =>
        new DateOnly(period / 12, period % 12 + 1, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The period of a date.</summary>
    public static int Period(DateOnly d) => d.Year * 12 + d.Month - 1;

    /// <summary>The earliest move date: after joining, at most <see cref="CompanyMoveLimits.MaxDaysBack"/> days ago, and in a month after the
    /// last approved payroll of both companies.</summary>
    public static DateOnly EarliestDate(DateOnly hireDate, DateOnly today, int? lastPaidHere, int? lastPaidThere)
    {
        var earliest = new[] { hireDate.AddDays(1), today.AddDays(-CompanyMoveLimits.MaxDaysBack) }.Max();
        var paid = Math.Max(lastPaidHere ?? int.MinValue, lastPaidThere ?? int.MinValue);
        if (paid != int.MinValue)
        {
            var firstOpen = new DateOnly((paid + 1) / 12, (paid + 1) % 12 + 1, 1);
            if (firstOpen > earliest) earliest = firstOpen;
        }
        return earliest;
    }

    /// <summary>The problem with a move date, or null.</summary>
    public static string? DateProblem(DateOnly moveDate, DateOnly hireDate, DateOnly today, int? lastPaidHere, string here, int? lastPaidThere,
        string there)
    {
        if (moveDate <= hireDate) return string.Format(CompanyMoveMessages.AfterJoiningFormat, Day(hireDate));
        if (moveDate < today.AddDays(-CompanyMoveLimits.MaxDaysBack)) return string.Format(CompanyMoveMessages.TooFarBackFormat, CompanyMoveLimits.MaxDaysBack);
        if (moveDate > today.AddDays(CompanyMoveLimits.MaxDaysAhead)) return string.Format(CompanyMoveMessages.TooFarAheadFormat, CompanyMoveLimits.MaxDaysAhead);
        // The month of the move must still be open in both companies: otherwise the old record was already paid for all of it.
        if (lastPaidHere is int p && Period(moveDate) <= p) return string.Format(CompanyMoveMessages.PayrollApprovedFormat, MonthName(p), here);
        if (lastPaidThere is int q && Period(moveDate) <= q) return string.Format(CompanyMoveMessages.PayrollApprovedFormat, MonthName(q), there);
        return null;
    }
}
