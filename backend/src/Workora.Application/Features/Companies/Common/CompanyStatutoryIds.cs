using System.Text.RegularExpressions;
using Workora.Application.Features.Payroll.Common;

namespace Workora.Application.Features.Companies.Common;

/// <summary>
/// Formats and cross-checks of a company's Indian statutory registrations (CIN, PAN, TAN, GSTIN, PF, ESIC, PT).
/// </summary>
public static class CompanyStatutoryIds
{
    /// <summary>GST state code (first two digits of a GSTIN) by two-letter state code.</summary>
    public static readonly IReadOnlyDictionary<string, string> GstStateCodes = new Dictionary<string, string>
    {
        ["JK"] = "01", ["HP"] = "02", ["PB"] = "03", ["CH"] = "04", ["UK"] = "05", ["HR"] = "06", ["DL"] = "07",
        ["RJ"] = "08", ["UP"] = "09", ["BR"] = "10", ["SK"] = "11", ["AR"] = "12", ["NL"] = "13", ["MN"] = "14",
        ["MZ"] = "15", ["TR"] = "16", ["ML"] = "17", ["AS"] = "18", ["WB"] = "19", ["JH"] = "20", ["OD"] = "21",
        ["CG"] = "22", ["MP"] = "23", ["GJ"] = "24", ["DH"] = "26", ["KA"] = "29", ["GA"] = "30", ["LD"] = "31",
        ["KL"] = "32", ["TN"] = "33", ["PY"] = "34", ["AN"] = "35", ["TS"] = "36", ["AP"] = "37", ["LA"] = "38",
    };

    /// <summary>Upper case without spaces; null when empty.</summary>
    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : Regex.Replace(value, "\\s+", string.Empty).ToUpperInvariant();

    /// <summary>Upper case without spaces, slashes or dashes, as EPFO codes are often written MH/BAN/12345.</summary>
    public static string? NormalizeCode(string? value) =>
        Normalize(value) is { } v ? Regex.Replace(v, "[/\\-]", string.Empty) : null;

    public static bool IsCin(string? v) => Matches(v, "^[LU][0-9]{5}[A-Z]{2}[0-9]{4}[A-Z]{3}[0-9]{6}$");
    public static bool IsPan(string? v) => Matches(v, "^[A-Z]{5}[0-9]{4}[A-Z]$");
    public static bool IsTan(string? v) => Matches(v, "^[A-Z]{4}[0-9]{5}[A-Z]$");
    public static bool IsGstin(string? v) => Matches(v, "^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$");
    public static bool IsPfCode(string? v) => v == null || Regex.IsMatch(v, "^[A-Z]{5}[0-9]{1,10}$");
    public static bool IsEsicCode(string? v) => Matches(v, "^[0-9]{17}$");
    public static bool IsPtNumber(string? v) => Matches(v, "^[A-Z0-9]{1,30}$");
    public static bool IsState(string? v) => v == null || ProfessionalTax.InIndia(v);

    /// <summary>True when the GSTIN carries the PAN in characters 3 to 12, or either is missing or malformed.</summary>
    public static bool GstinMatchesPan(string? gstin, string? pan) =>
        !IsGstin(gstin) || gstin == null || !IsPan(pan) || pan == null || gstin.Substring(2, 10) == pan;

    /// <summary>True when the GSTIN starts with the state's GST code, or either is missing or unknown.</summary>
    public static bool GstinMatchesState(string? gstin, string? state) =>
        gstin == null || !IsGstin(gstin) || state == null || !GstStateCodes.TryGetValue(state, out var code) || gstin.StartsWith(code, StringComparison.Ordinal);

    private static bool Matches(string? value, string pattern) => value == null || Regex.IsMatch(value, pattern);
}
