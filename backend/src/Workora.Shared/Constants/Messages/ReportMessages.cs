namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages and labels of the reports module.</summary>
public static class ReportMessages
{
    /// <summary>The caller may not see the report.</summary>
    public const string ActionNotAllowed = "You cannot see this report.";

    /// <summary>Payroll cost needs payroll access.</summary>
    public const string PayrollNotAllowed = "Payroll cost is shown only to people with payroll access.";

    /// <summary>Only people with more than one company may combine them.</summary>
    public const string AllCompaniesNotAllowed = "You can see one company at a time.";

    /// <summary>A manager's reports cover their team; they need an employee profile.</summary>
    public const string NotLinked = "Your sign-in is not linked to an employee profile.";

    /// <summary>Payroll figures are not shown in support mode without sensitive-data access.</summary>
    public const string PayrollNotAvailableInSupport = "Payroll figures are not available in support mode without sensitive-data access.";

    /// <summary>Invalid year.</summary>
    public const string ChooseYear = "Choose a year between 2000 and 2100.";

    /// <summary>Invalid month.</summary>
    public const string ChooseMonth = "Choose a month from 1 to 12.";

    /// <summary>Invalid number of months.</summary>
    public const string ChooseMonths = "Choose between 1 and 24 months.";

    /// <summary>Unknown report.</summary>
    public const string ChooseReport = "Choose a report.";

    /// <summary>Scope label of a manager's report.</summary>
    public const string YourTeam = "Your team";

    /// <summary>Scope label of a report over every company.</summary>
    public const string AllCompanies = "All companies";

    /// <summary>Gender labels.</summary>
    public const string Male = "Male";

    /// <summary>Gender label.</summary>
    public const string Female = "Female";

    /// <summary>Gender label.</summary>
    public const string OtherGender = "Other";

    /// <summary>Gender label.</summary>
    public const string NotSaid = "Not said";

    /// <summary>Employment type label.</summary>
    public const string FullTime = "Full time";

    /// <summary>Employment type label.</summary>
    public const string PartTime = "Part time";

    /// <summary>Employment type label.</summary>
    public const string Contract = "Contract";

    /// <summary>Employment type label.</summary>
    public const string Intern = "Intern";

    /// <summary>Status label.</summary>
    public const string Active = "Active";

    /// <summary>Status label.</summary>
    public const string Probation = "Probation";

    /// <summary>Status label.</summary>
    public const string OnLeave = "On leave";

    /// <summary>Exit kind label.</summary>
    public const string Resigned = "Resigned";

    /// <summary>Exit kind label.</summary>
    public const string Terminated = "Terminated";
}
