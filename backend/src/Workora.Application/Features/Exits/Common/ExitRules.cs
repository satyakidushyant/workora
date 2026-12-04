using System.Globalization;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Exits.Common;

/// <summary>The rules of exits that need no database.</summary>
public static class ExitRules
{
    /// <summary>A date as words, e.g. 1 Apr 2026.</summary>
    public static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// The problem with a last working day, or null: not before joining, within <see cref="ExitLimits.MaxDaysAhead"/> days, and not in the
    /// past when <paramref name="mayBePast"/> is false (an employee resigning).
    /// </summary>
    public static string? LastDayProblem(Employee employee, DateOnly lastDay, DateOnly today, bool mayBePast)
    {
        if (lastDay < employee.HireDate)
            return string.Format(ExitMessages.BeforeJoiningFormat, $"{employee.FirstName} {employee.LastName}".Trim(), Day(employee.HireDate));
        if (!mayBePast && lastDay < today) return ExitMessages.DateInPast;
        if (lastDay > today.AddDays(ExitLimits.MaxDaysAhead)) return string.Format(ExitMessages.TooFarAheadFormat, ExitLimits.MaxDaysAhead);
        return null;
    }

    /// <summary>Why the exit cannot be completed yet, or null: open steps, assets still out, or the last working day not reached.</summary>
    public static string? CompleteBlockedBy(EmployeeExit exit, int assetsOut, DateOnly today)
    {
        if (exit.Status != ExitStatus.InClearance) return ExitMessages.NotInClearance;
        var open = exit.Items.Count(i => !i.IsDone);
        if (open > 0) return string.Format(ExitMessages.StepsOpenFormat, open);
        if (assetsOut > 0) return string.Format(ExitMessages.AssetsOutFormat, assetsOut);
        if (today < exit.LastWorkingDay) return string.Format(ExitMessages.NotYetFormat, Day(exit.LastWorkingDay));
        return null;
    }

    /// <summary>Whether an employee has left.</summary>
    public static bool HasLeft(Employee e) => e.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated;
}
