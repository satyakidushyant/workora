namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Salary structure line codes that mark statutory deductions.
/// </summary>
public static class StatutoryCodes
{
    /// <summary>Employee provident fund contribution.</summary>
    public const string Pf = "PF";

    /// <summary>Employee state insurance contribution.</summary>
    public const string Esi = "ESI";

    /// <summary>Professional tax.</summary>
    public const string Pt = "PT";

    /// <summary>Income tax deducted at source.</summary>
    public const string Tds = "TDS";
}
