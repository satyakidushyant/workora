using System.Globalization;

namespace Workora.Application.Features.SystemSettings.Common;

/// <summary>
/// One company setting: what it controls, its built-in default (the rule that applied before settings existed) and its bounds.
/// With <see cref="PlatformDefault"/> Workora staff may set a platform default, which companies without their own value use instead.
/// </summary>
public sealed record CompanySetting(string Key, string Group, string Label, string Description, string Unit, decimal Default, decimal Min,
    decimal Max, bool WholeNumber, bool IsSwitch = false, string? ZeroText = null, bool PlatformDefault = true)
{
    /// <summary>True when <paramref name="value"/> may be saved; 0 also when the setting has a <see cref="ZeroText"/>.</summary>
    public bool Allows(decimal value) =>
        (ZeroText != null && value == 0m) || (value >= Min && value <= Max && (!WholeNumber || value == decimal.Truncate(value)));

    /// <summary>The value as stored in <c>system_settings.value</c>.</summary>
    public static string Store(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>A stored value, or the built-in default when it is missing, unreadable or out of bounds.</summary>
    public decimal Read(string? stored) => Read(stored, Default);

    /// <summary>A stored value, or <paramref name="usual"/> when it is missing, unreadable or out of bounds.</summary>
    public decimal Read(string? stored, decimal usual) => TryRead(stored, out var v) ? v : usual;

    /// <summary>True when <paramref name="stored"/> is a value this setting allows.</summary>
    public bool TryRead(string? stored, out decimal value) =>
        decimal.TryParse(stored, NumberStyles.Number, CultureInfo.InvariantCulture, out value) && Allows(value);

    /// <summary>The value a company without its own uses: the platform value when there is a usable one, else the built-in default.</summary>
    public decimal Usual(string? platformValue) => PlatformDefault ? Read(platformValue) : Default;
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

    /// <summary>Travel allowance per km to client visits (FR-27.3). 0: no travel allowance.</summary>
    public static readonly CompanySetting TravelRatePerKm = new("field.travelRatePerKm", "Field work", "Travel allowance per km",
        "Field employees can claim a travel allowance once a month is over, for the kilometres Workora worked out on the way to their client visits, at this rate. The claim is approved and paid like any other expense claim. Off: no travel allowance.",
        "₹ per km", 0m, 0.5m, 100m, false, ZeroText: "Off");

    /// <summary>The largest loan an employee may ask for.</summary>
    public static readonly CompanySetting LoanMaxAmount = new("loans.maxAmount", "Loans", "Largest loan",
        "The most an employee may ask to borrow.", "₹", 1_000_000m, 1m, 10_000_000m, true);

    /// <summary>The longest loan repayment.</summary>
    public static readonly CompanySetting LoanMaxTenure = new("loans.maxTenureMonths", "Loans", "Longest repayment",
        "The most months a loan may be repaid over.", "months", 60m, 1m, 120m, true);

    /// <summary>How long an offer letter link works.</summary>
    public static readonly CompanySetting OfferLinkDays = new("recruitment.offerLinkDays", "Recruitment", "Offer link works for",
        "How many days a candidate's offer letter link works after it is sent.", "days", 7m, 1m, 60m, true);

    /// <summary>On (1): web check-ins and check-outs take the browser's location, refused beyond the branch radius (FR-17.1).</summary>
    public static readonly CompanySetting AttendanceLocation = new("attendance.recordLocation", "Attendance", "Record check-in location",
        "When on, checking in and out in Workora needs the browser's location. It is kept with the time and shown in the attendance register with the distance from the branch, and a check-in further than the branch's radius (when the branch has one) is refused.",
        "", 0m, 0m, 1m, true, IsSwitch: true);

    /// <summary>On (1): web check-ins and check-outs need a selfie (FR-17.1).</summary>
    public static readonly CompanySetting AttendanceSelfie = new("attendance.selfie", "Attendance", "Selfie with check-in",
        "When on, checking in and out in Workora needs a photo taken with the camera. HR and managers who see the attendance register can open it.",
        "", 0m, 0m, 1m, true, IsSwitch: true);

    /// <summary>On (1): a correction the manager approves also needs HR before the attendance changes (FR-19.2).</summary>
    public static readonly CompanySetting CorrectionHrApproval = new("attendance.hrConfirmsCorrections", "Attendance", "HR confirms corrections",
        "When on, an attendance correction approved by the employee's manager also needs HR approval before the attendance changes.", "", 0m, 0m, 1m, true,
        IsSwitch: true);

    /// <summary>Whether leave years follow the company's financial year instead of January to December.</summary>
    public static readonly CompanySetting LeaveFollowsFinancialYear = new("leave.followsFinancialYear", "Leave", "Leave year follows the financial year",
        "When on, leave balances, the monthly credit, carry-forward and encashment run over the company's financial year (for example April to March) instead of January to December. It can be changed only until leave is first applied for.",
        "", 0m, 0m, 1m, true, IsSwitch: true, PlatformDefault: false);

    /// <summary>Overtime hours a day paid at <see cref="OvertimeRate"/>; later hours that day are paid at <see cref="OvertimeHigherRate"/>. 0: no slab.</summary>
    public static readonly CompanySetting OvertimeFirstRateHours = new("overtime.firstRateHours", "Overtime", "Hours a day at the overtime pay rate",
        "Overtime hours in a day paid at the overtime pay rate. Hours after them that day are paid at the rate below. Off: every hour at the overtime pay rate.",
        "hours", 0m, 0.5m, 12m, false, ZeroText: "Off");

    /// <summary>The rate for overtime hours after <see cref="OvertimeFirstRateHours"/> in a day. 0: the overtime pay rate.</summary>
    public static readonly CompanySetting OvertimeHigherRate = new("overtime.higherRate", "Overtime", "Rate after those hours",
        "Overtime hours in a day after the hours at the overtime pay rate are paid at this many times the hourly basic.",
        "× hourly basic", 0m, 1m, 4m, false, ZeroText: "Same as the overtime pay rate");

    /// <summary>The rate for every overtime hour on a weekly day off or a holiday. 0: priced like any other day.</summary>
    public static readonly CompanySetting OvertimeDayOffRate = new("overtime.dayOffRate", "Overtime", "Rate on days off and holidays",
        "Overtime on the employee's weekly day off or a company holiday is paid at this many times the hourly basic, every hour.",
        "× hourly basic", 0m, 1m, 4m, false, ZeroText: "Same as other days");

    /// <summary>Every setting, in the order the page shows them.</summary>
    /// <summary>On (1): employees are reminded each morning of yesterday's missing check-out or attendance (FR-37.1).</summary>
    public static readonly CompanySetting MissedPunchReminders = new("notifications.missedPunchReminders", "Notifications", "Missed punch reminders",
        "When on, each morning employees are reminded of the day before if they checked in without checking out, or if nothing was recorded on a working day (only on days the company recorded any attendance).",
        "", 1m, 0m, 1m, true, IsSwitch: true);

    /// <summary>On (1): employees and HR are reminded of documents expiring within 30 days, within 7 days, and expired (FR-37.1).</summary>
    public static readonly CompanySetting DocumentExpiryReminders = new("notifications.documentExpiryReminders", "Notifications", "Document expiry reminders",
        "When on, employees are reminded 30 days and 7 days before one of their documents expires and when it has expired, and HR gets a summary on the days anything new comes up.",
        "", 1m, 0m, 1m, true, IsSwitch: true);

    /// <summary>Notifications also go by email (FR-37.2).</summary>
    public static readonly CompanySetting EmailNotifications = new("notifications.email", "Notifications", "Email notifications",
        "When on, each notification is also sent by email to people with an email address, from the company's sender name and in its wording.",
        "", 1m, 0m, 1m, true, IsSwitch: true);

    public static readonly CompanySetting SmsNotifications = new("notifications.sms", "Notifications", "Text message notifications",
        "When on, decisions on an employee's own requests (leave, expense claims, attendance corrections, shift swaps, leave encashment), a pay rise and a new payslip are also sent as a short text message to the mobile number on their employee record. Texts go out through the text message service Workora is set up with.",
        "", 0m, 0m, 1m, true, IsSwitch: true);

    public static readonly CompanySetting PushNotifications = new("notifications.push", "Notifications", "Push notifications",
        "When on, people who turn on push notifications in their browser or on their phone (from their Notifications page) get each of their notifications there as well, even when Workora is not open.",
        "", 1m, 0m, 1m, true, IsSwitch: true);

    public static readonly IReadOnlyList<CompanySetting> All = new[] { OvertimeRate, OvertimeDaysBack, OvertimeFirstRateHours, OvertimeHigherRate, OvertimeDayOffRate, CorrectionHrApproval, AttendanceLocation, AttendanceSelfie, LeaveFollowsFinancialYear, ExpenseMaxClaim, TravelRatePerKm, LoanMaxAmount, LoanMaxTenure, OfferLinkDays, MissedPunchReminders, DocumentExpiryReminders, EmailNotifications, SmsNotifications, PushNotifications };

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
