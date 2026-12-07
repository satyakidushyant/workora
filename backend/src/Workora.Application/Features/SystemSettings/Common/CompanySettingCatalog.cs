using System.Globalization;

namespace Workora.Application.Features.SystemSettings.Common;

/// <summary>One company setting: what it controls, its default (the rule that applied before settings existed) and its bounds.</summary>
public sealed record CompanySetting(string Key, string Group, string Label, string Description, string Unit, decimal Default, decimal Min,
    decimal Max, bool WholeNumber, bool IsSwitch = false)
{
    /// <summary>True when <paramref name="value"/> may be saved.</summary>
    public bool Allows(decimal value) => value >= Min && value <= Max && (!WholeNumber || value == decimal.Truncate(value));

    /// <summary>The value as stored in <c>system_settings.value</c>.</summary>
    public static string Store(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>A stored value, or the default when it is missing, unreadable or out of bounds.</summary>
    public decimal Read(string? stored) =>
        decimal.TryParse(stored, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && Allows(v) ? v : Default;
}

/// <summary>
/// The company settings. Each one is read by the module it names; a company without a stored value gets the default.
/// Other keys in <c>system_settings</c> (the weekly days off) belong to their own pages and are not listed here.
/// </summary>
public static class CompanySettingCatalog
{
    /// <summary>Overtime is paid at this many times the hourly basic.</summary>
    public static readonly CompanySetting OvertimeRate = new("payroll.overtimeRate", "Payroll", "Overtime pay rate",
        "Approved overtime is paid at this many times the hourly basic (monthly basic ÷ 26 days ÷ 8 hours).", "× hourly basic", 2m, 1m, 4m, false);

    /// <summary>How many days after the day worked overtime may be asked for.</summary>
    public static readonly CompanySetting OvertimeDaysBack = new("overtime.maxDaysBack", "Overtime", "Ask for overtime within",
        "How many days after the day worked an employee may still ask for overtime.", "days", 60m, 1m, 365m, true);

    /// <summary>The largest single expense claim.</summary>
    public static readonly CompanySetting ExpenseMaxClaim = new("expenses.maxClaimAmount", "Expenses", "Largest expense claim",
        "The most one expense claim may be for.", "₹", 500_000m, 1m, 10_000_000m, true);

    /// <summary>The largest loan an employee may ask for.</summary>
    public static readonly CompanySetting LoanMaxAmount = new("loans.maxAmount", "Loans", "Largest loan",
        "The most an employee may ask to borrow.", "₹", 1_000_000m, 1m, 10_000_000m, true);

    /// <summary>The longest loan repayment.</summary>
    public static readonly CompanySetting LoanMaxTenure = new("loans.maxTenureMonths", "Loans", "Longest repayment",
        "The most months a loan may be repaid over.", "months", 60m, 1m, 120m, true);

    /// <summary>How long an offer letter link works.</summary>
    public static readonly CompanySetting OfferLinkDays = new("recruitment.offerLinkDays", "Recruitment", "Offer link works for",
        "How many days a candidate's offer letter link works after it is sent.", "days", 7m, 1m, 60m, true);

    /// <summary>Every setting, in the order the page shows them.</summary>
    /// <summary>On (1): a correction the manager approves also needs HR before the attendance changes (FR-19.2).</summary>
    public static readonly CompanySetting CorrectionHrApproval = new("attendance.hrConfirmsCorrections", "Attendance", "HR confirms corrections",
        "When on, an attendance correction approved by the employee's manager also needs HR approval before the attendance changes.", "", 0m, 0m, 1m, true,
        IsSwitch: true);

    /// <summary>Whether leave years follow the company's financial year instead of January to December.</summary>
    public static readonly CompanySetting LeaveFollowsFinancialYear = new("leave.followsFinancialYear", "Leave", "Leave year follows the financial year",
        "When on, leave balances, the monthly credit, carry-forward and encashment run over the company's financial year (for example April to March) instead of January to December. It can be changed only until leave is first applied for.",
        "", 0m, 0m, 1m, true, IsSwitch: true);

    public static readonly IReadOnlyList<CompanySetting> All = new[] { OvertimeRate, OvertimeDaysBack, CorrectionHrApproval, LeaveFollowsFinancialYear, ExpenseMaxClaim, LoanMaxAmount, LoanMaxTenure, OfferLinkDays };

    /// <summary>The setting with this key (case ignored), or null.</summary>
    public static CompanySetting? Find(string? key) => All.FirstOrDefault(s => string.Equals(s.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>An amount in Indian grouping, e.g. 5,00,000 or 1,00,00,000; up to two decimals.</summary>
    public static string Amount(decimal value)
    {
        var whole = decimal.Truncate(Math.Abs(value));
        var digits = whole.ToString(CultureInfo.InvariantCulture);
        string grouped;
        if (digits.Length <= 3) grouped = digits;
        else
        {
            var head = digits[..^3];
            var parts = new List<string>();
            while (head.Length > 2) { parts.Insert(0, head[^2..]); head = head[..^2]; }
            if (head.Length > 0) parts.Insert(0, head);
            grouped = string.Join(",", parts) + "," + digits[^3..];
        }
        var fraction = Math.Abs(value) - whole;
        var text = fraction == 0 ? grouped : grouped + fraction.ToString("0.##", CultureInfo.InvariantCulture)[1..];
        return value < 0 ? "-" + text : text;
    }
}
