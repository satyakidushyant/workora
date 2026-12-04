namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of the reports module.
/// </summary>
public static class ReportLimits
{
    /// <summary>Months in the headcount trend.</summary>
    public const int TrendMonths = 12;

    /// <summary>Default months of payroll cost.</summary>
    public const int DefaultPayrollMonths = 12;

    /// <summary>Most months of payroll cost.</summary>
    public const int MaxPayrollMonths = 24;

    /// <summary>Earliest year a report covers.</summary>
    public const int MinYear = 2000;

    /// <summary>Latest year a report covers.</summary>
    public const int MaxYear = 2100;

    /// <summary>Most people listed as leavers in the attrition report.</summary>
    public const int MaxLeaversListed = 500;
}
