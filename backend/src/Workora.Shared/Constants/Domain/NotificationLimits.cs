namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits and links of the notifications module.
/// </summary>
public static class NotificationLimits
{
    /// <summary>Longest title kept; a longer one is cut.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Longest message kept; a longer one is cut.</summary>
    public const int MessageMaxLength = 1000;

    /// <summary>Longest link kept.</summary>
    public const int ActionUrlMaxLength = 500;

    /// <summary>Page size when none is asked for.</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Largest page of notifications.</summary>
    public const int MaxPageSize = 50;

    /// <summary>How dates are written in notifications.</summary>
    public const string DateFormat = "dd MMM yyyy";

    /// <summary>How months are written in notifications.</summary>
    public const string MonthFormat = "MMMM yyyy";

    /// <summary>Leave requests waiting for a decision.</summary>
    public const string LeaveApprovalsUrl = "/app/leave";

    /// <summary>The employee's own leave.</summary>
    public const string MyLeaveUrl = "/app/leave/my";

    /// <summary>The employee's payslips.</summary>
    public const string MyPayslipsUrl = "/app/my/payslips";

    /// <summary>The employee's tax declaration and proofs.</summary>
    public const string MyTaxUrl = "/app/my/tax";

    /// <summary>The employee's expense claims.</summary>
    public const string MyExpensesUrl = "/app/my/expenses";

    /// <summary>One task; {0} is its uuid.</summary>
    public const string TaskUrlFormat = "/app/tasks/{0}";

    /// <summary>One helpdesk ticket for the people working on it; {0} is its uuid.</summary>
    public const string TicketUrlFormat = "/app/helpdesk/{0}";

    /// <summary>The employee's own helpdesk tickets.</summary>
    public const string MyTicketsUrl = "/app/my/helpdesk";

    /// <summary>The employee's documents.</summary>
    public const string MyDocumentsUrl = "/app/my/documents";

    /// <summary>The employee's own loans and advances.</summary>
    public const string MyLoansUrl = "/app/my/loans";

    /// <summary>The employee's own profile.</summary>
    public const string MyProfileUrl = "/app/my/profile";

    /// <summary>Exits for HR.</summary>
    public const string ExitsUrl = "/app/exits";

    /// <summary>The employee's own resignation.</summary>
    public const string MyExitUrl = "/app/my/exit";

    /// <summary>Salary revisions waiting for a decision.</summary>
    public const string SalaryRevisionsUrl = "/app/salary-revisions";

    /// <summary>Attendance corrections waiting for a decision.</summary>
    public const string CorrectionsUrl = "/app/attendance/corrections";

    /// <summary>The employee's own attendance.</summary>
    public const string MyAttendanceUrl = "/app/my/attendance";

    /// <summary>Shift swap requests.</summary>
    public const string ShiftSwapsUrl = "/app/shifts/swaps";

    /// <summary>Leave encashment requests.</summary>
    public const string LeaveEncashmentsUrl = "/app/leave/encashments";

    /// <summary>The company's documents expiring within 30 days.</summary>
    public const string ExpiringDocumentsUrl = "/app/documents?expiry=1";

    /// <summary>A candidate's page; the uuid follows.</summary>
    public const string CandidateUrl = "/app/recruitment/candidates/";

    /// <summary>The audit log's sign-in history.</summary>
    public const string AuditSignInsUrl = "/app/audit?tab=signins";
}
