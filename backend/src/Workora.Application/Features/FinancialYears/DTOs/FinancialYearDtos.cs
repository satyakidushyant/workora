using Workora.Application.Features.FinancialYears.Common;
using Workora.Domain.Entities;

namespace Workora.Application.Features.FinancialYears.DTOs;

/// <summary>A financial year with its status and what the caller may do.</summary>
public sealed record FinancialYearDto(Guid Id, string Name, DateOnly StartDate, DateOnly EndDate, int Months, bool IsCurrent, bool IsClosed,
    bool ContainsToday, string Status, FinancialYearActions Actions)
{
    /// <summary>Maps a year.</summary>
    public static FinancialYearDto From(FinancialYear y, IReadOnlyCollection<FinancialYear> all, DateOnly today, bool canManage) =>
        new(y.Uuid, y.Name, y.StartDate, y.EndDate, FinancialYearRules.Months(y.StartDate, y.EndDate), y.IsCurrent, y.IsClosed,
            y.StartDate <= today && today <= y.EndDate, FinancialYearRules.Status(y, today), FinancialYearRules.Actions(all, y, today, canManage));
}

/// <summary>The year to suggest adding next.</summary>
public sealed record SuggestedFinancialYearDto(string Name, DateOnly StartDate, DateOnly EndDate);

/// <summary>The active company's financial years, newest first, with the current one and the suggested next.</summary>
public sealed record FinancialYearListDto(IReadOnlyList<FinancialYearDto> Items, FinancialYearDto? Current, SuggestedFinancialYearDto Suggested,
    int FiscalYearStartMonth, bool CanManage);

/// <summary>The current year and the year containing today (they differ when the next year has not been made current).</summary>
public sealed record CurrentFinancialYearDto(FinancialYearDto? Current, FinancialYearDto? ContainingToday);
