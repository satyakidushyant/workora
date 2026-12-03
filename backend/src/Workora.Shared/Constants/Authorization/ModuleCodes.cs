namespace Workora.Shared.Constants.Authorization;

/// <summary>
/// Licensable module codes (TechnicalDocument.md §6.5). A tenant may use a module only when it is in the
/// tenant's effective module set: plan modules plus enabled overrides minus disabled overrides.
/// </summary>
public static class ModuleCodes
{
    /// <summary>Authentication and sessions (always licensed).</summary>
    public const string Auth = "AUTH";

    /// <summary>User accounts.</summary>
    public const string Users = "USERS";

    /// <summary>Roles and permissions.</summary>
    public const string Roles = "ROLES";

    /// <summary>Company profile and legal entities.</summary>
    public const string Company = "COMPANY";

    /// <summary>Branches.</summary>
    public const string Branches = "BRANCHES";

    /// <summary>Departments.</summary>
    public const string Departments = "DEPARTMENTS";

    /// <summary>Designations.</summary>
    public const string Designations = "DESIGNATIONS";

    /// <summary>Financial years.</summary>
    public const string FinancialYear = "FINANCIAL_YEAR";

    /// <summary>Holidays.</summary>
    public const string Holidays = "HOLIDAYS";

    /// <summary>Weekly-off policy.</summary>
    public const string WeeklyOff = "WEEKLY_OFF";

    /// <summary>Employee master.</summary>
    public const string Employee = "EMPLOYEE";

    /// <summary>Recruitment.</summary>
    public const string Recruitment = "RECRUITMENT";

    /// <summary>Onboarding.</summary>
    public const string Onboarding = "ONBOARDING";

    /// <summary>Transfers, promotions and exit.</summary>
    public const string Lifecycle = "LIFECYCLE";

    /// <summary>Attendance.</summary>
    public const string Attendance = "ATTENDANCE";

    /// <summary>Overtime.</summary>
    public const string Overtime = "OVERTIME";

    /// <summary>Attendance regularization.</summary>
    public const string Regularization = "REGULARIZATION";

    /// <summary>Shifts.</summary>
    public const string Shifts = "SHIFTS";

    /// <summary>Leave types and policies.</summary>
    public const string LeaveTypes = "LEAVE_TYPES";

    /// <summary>Leave applications and balances.</summary>
    public const string LeaveManagement = "LEAVE_MGMT";

    /// <summary>Salary structures and payheads.</summary>
    public const string SalaryStructure = "SALARY_STRUCT";

    /// <summary>Salary revisions.</summary>
    public const string SalaryRevision = "SALARY_REVISE";

    /// <summary>Loans and advances.</summary>
    public const string Loans = "LOANS";

    /// <summary>Expense claims.</summary>
    public const string Expenses = "EXPENSES";

    /// <summary>Field tracking.</summary>
    public const string FieldTracking = "FIELD_TRACK";

    /// <summary>Payroll.</summary>
    public const string Payroll = "PAYROLL";

    /// <summary>Statutory compliance.</summary>
    public const string Compliance = "COMPLIANCE";

    /// <summary>Assets.</summary>
    public const string Assets = "ASSETS";

    /// <summary>Tasks.</summary>
    public const string Tasks = "TASKS";

    /// <summary>Performance.</summary>
    public const string Performance = "PERFORMANCE";

    /// <summary>Helpdesk.</summary>
    public const string Helpdesk = "HELPDESK";

    /// <summary>Documents.</summary>
    public const string Documents = "DOCUMENTS";

    /// <summary>Policies.</summary>
    public const string Policies = "POLICIES";

    /// <summary>Workora AI.</summary>
    public const string WorkoraAi = "WORKORA_AI";

    /// <summary>Notifications.</summary>
    public const string Notifications = "NOTIFICATIONS";

    /// <summary>Reports and dashboards.</summary>
    public const string Reports = "REPORTS";

    /// <summary>
    /// Modules every tenant has whatever the plan: without them the app cannot be used or administered.
    /// </summary>
    public static readonly IReadOnlyList<string> Core = new[]
    {
        Auth, Users, Roles, Company, Branches, Departments, Designations, FinancialYear, Holidays, WeeklyOff,
        Employee, Notifications, Reports
    };

    /// <summary>Every tenant-licensable module code.</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        Auth, Users, Roles, Company, Branches, Departments, Designations, FinancialYear, Holidays, WeeklyOff,
        Employee, Recruitment, Onboarding, Lifecycle, Attendance, Overtime, Regularization, Shifts, LeaveTypes,
        LeaveManagement, SalaryStructure, SalaryRevision, Loans, Expenses, FieldTracking, Payroll, Compliance,
        Assets, Tasks, Performance, Helpdesk, Documents, Policies, WorkoraAi, Notifications, Reports
    };

    /// <summary>Returns whether <paramref name="code"/> is a known module code (case-sensitive, upper case).</summary>
    public static bool IsKnown(string code) => All.Contains(code);
}
