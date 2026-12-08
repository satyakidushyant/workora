namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of the consolidated payroll view (FR-28.8).</summary>
public static class ConsolidatedPayrollLimits
{
    /// <summary>The most months one view covers.</summary>
    public const int MaxMonths = 24;

    /// <summary>The month a financial year starts in (April); the default view runs from it to the current month.</summary>
    public const int FinancialYearStartMonth = 4;

    /// <summary>How a month is written in requests and answers.</summary>
    public const string MonthFormat = "yyyy-MM";
}
