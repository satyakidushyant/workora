namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages of the consolidated payroll view.</summary>
public static class ConsolidatedPayrollMessages
{
    /// <summary>No company to show.</summary>
    public const string NoCompany = "You have no company to show payroll for.";

    /// <summary>A month is not yyyy-MM.</summary>
    public const string MonthInvalid = "Write months as yyyy-MM, for example 2026-04.";

    /// <summary>The range runs backwards.</summary>
    public const string RangeBackwards = "The last month cannot be before the first.";

    /// <summary>The range is too long.</summary>
    public const string RangeTooLong = "Choose at most 24 months.";
}
