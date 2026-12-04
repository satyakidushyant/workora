namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages, labels and model instructions of the AI assistant.</summary>
public static class AiMessages
{
    /// <summary>The question is empty.</summary>
    public const string QuestionRequired = "Type a question.";

    /// <summary>The question is too long.</summary>
    public const string QuestionTooLong = "Keep the question under 1,000 characters.";

    /// <summary>Too many earlier turns were sent.</summary>
    public const string HistoryTooLong = "Send at most 10 earlier messages.";

    /// <summary>An earlier turn is empty or too long.</summary>
    public const string HistoryTurnInvalid = "Each earlier message must have text of at most 4,000 characters.";

    /// <summary>What the assistant can do.</summary>
    public const string Help = "I can answer questions about your leave balance, attendance, payslips, policies, documents, tasks and holidays. Try one of the questions below.";

    /// <summary>The question matched nothing.</summary>
    public const string NotUnderstood = "I could not match that question to anything I can look up. I can answer questions about your leave balance, attendance, payslips, policies, documents, tasks and holidays.";

    /// <summary>The caller has no access to the topic.</summary>
    public const string TopicNotAllowed = "You do not have access to that information.";

    /// <summary>The company's plan does not include the topic's module.</summary>
    public const string TopicNotInPlan = "That part of Workora is not included in your company's plan.";

    /// <summary>A topic needs an employee profile.</summary>
    public const string NotLinked = "Your sign-in is not linked to an employee profile.";

    /// <summary>Leave balances of a year.</summary>
    public const string LeaveBalanceFormat = "Here is your leave for {0}.";

    /// <summary>No leave balances.</summary>
    public const string NoLeaveBalancesFormat = "You have no leave balances for {0} yet.";

    /// <summary>Days left of a leave type.</summary>
    public const string DaysLeftFormat = "{0:0.##} of {1:0.##} days left";

    /// <summary>Days left of a leave type, with days waiting for approval.</summary>
    public const string DaysLeftPendingFormat = "{0:0.##} of {1:0.##} days left, {2:0.##} waiting for approval";

    /// <summary>Checked in, not out yet.</summary>
    public const string CheckedInFormat = "Today you checked in at {0:HH:mm} and have not checked out yet.";

    /// <summary>Checked in and out.</summary>
    public const string CheckedInOutFormat = "Today you checked in at {0:HH:mm} and out at {1:HH:mm}: {2:0.##} hours.";

    /// <summary>Attendance marked without a check-in time.</summary>
    public const string MarkedTodayFormat = "Your attendance today is marked as {0}.";

    /// <summary>Attendance status: present.</summary>
    public const string StatusPresent = "present";

    /// <summary>Attendance status: late.</summary>
    public const string StatusLate = "late";

    /// <summary>Attendance status: half day.</summary>
    public const string StatusHalfDay = "a half day";

    /// <summary>Attendance status: absent.</summary>
    public const string StatusAbsent = "absent";

    /// <summary>Attendance status: on leave.</summary>
    public const string StatusOnLeave = "on leave";

    /// <summary>Attendance status: holiday.</summary>
    public const string StatusHoliday = "a holiday";

    /// <summary>Attendance status: weekly off.</summary>
    public const string StatusWeekend = "a weekly off";

    /// <summary>Not checked in.</summary>
    public const string NotCheckedIn = "You have not checked in today.";

    /// <summary>Attendance of a month.</summary>
    public const string AttendanceMonthFormat = "In {0:MMMM yyyy} so far you were present on {1} of {2} working days.";

    /// <summary>Present days label.</summary>
    public const string PresentDays = "Present days";

    /// <summary>Late days label.</summary>
    public const string LateDays = "Late days";

    /// <summary>Half days label.</summary>
    public const string HalfDays = "Half days";

    /// <summary>Absent days label.</summary>
    public const string AbsentDays = "Absent days";

    /// <summary>Leave days label.</summary>
    public const string LeaveDays = "Leave days";

    /// <summary>Hours worked label.</summary>
    public const string HoursWorked = "Hours worked";

    /// <summary>A number of hours.</summary>
    public const string HoursFormat = "{0:0.##} hours";

    /// <summary>The latest payslip.</summary>
    public const string PayslipFormat = "Your latest payslip is for {0:MMMM yyyy}: net pay {1:N2}.";

    /// <summary>No payslips.</summary>
    public const string NoPayslips = "You have no payslips yet.";

    /// <summary>Gross pay label.</summary>
    public const string GrossPay = "Gross pay";

    /// <summary>Deductions label.</summary>
    public const string Deductions = "Deductions";

    /// <summary>Net pay label.</summary>
    public const string NetPay = "Net pay";

    /// <summary>Payment label.</summary>
    public const string Payment = "Payment";

    /// <summary>A money amount.</summary>
    public const string AmountFormat = "{0:N2}";

    /// <summary>Paid on a date.</summary>
    public const string PaidOnFormat = "Paid on {0:dd MMM yyyy}";

    /// <summary>Not paid yet.</summary>
    public const string NotPaid = "Not paid yet";

    /// <summary>Policies matching a search.</summary>
    public const string PoliciesFoundFormat = "Published policies about \"{1}\": {0}.";

    /// <summary>All published policies.</summary>
    public const string PoliciesFormat = "Published policies: {0}.";

    /// <summary>Policies waiting for the caller's acknowledgment.</summary>
    public const string PoliciesToAcknowledgeFormat = " Waiting for your acknowledgment: {0}.";

    /// <summary>No policy matches a search.</summary>
    public const string NoPoliciesFoundFormat = "No published policy matches \"{0}\".";

    /// <summary>No published policies.</summary>
    public const string NoPolicies = "Your company has no published policies yet.";

    /// <summary>A policy the caller still has to acknowledge.</summary>
    public const string NeedsYourAcknowledgment = "Needs your acknowledgment";

    /// <summary>A policy with no summary.</summary>
    public const string EffectiveFromFormat = "In effect from {0:dd MMM yyyy}";

    /// <summary>The caller's documents.</summary>
    public const string DocumentsFormat = "Your documents: {0}.";

    /// <summary>Documents needing attention.</summary>
    public const string DocumentsAttentionFormat = " Needing attention: {0}.";

    /// <summary>No documents.</summary>
    public const string NoDocuments = "You have no documents yet.";

    /// <summary>A document waiting for HR.</summary>
    public const string DocumentPending = "Waiting for HR to check";

    /// <summary>A rejected document.</summary>
    public const string DocumentRejected = "Rejected, upload it again";

    /// <summary>An expired document.</summary>
    public const string DocumentExpired = "Expired";

    /// <summary>A document expiring soon.</summary>
    public const string DocumentExpiresInFormat = "Expires in {0} days";

    /// <summary>A checked document.</summary>
    public const string DocumentVerified = "Checked";

    /// <summary>Open tasks.</summary>
    public const string TasksFormat = "Your open tasks: {0}.";

    /// <summary>Overdue tasks.</summary>
    public const string TasksOverdueFormat = " Overdue: {0}.";

    /// <summary>No open tasks.</summary>
    public const string NoTasks = "You have no open tasks.";

    /// <summary>A task's due date.</summary>
    public const string DueFormat = "Due {0:dd MMM yyyy}";

    /// <summary>An overdue task.</summary>
    public const string OverdueFormat = "Overdue since {0:dd MMM yyyy}";

    /// <summary>Coming holidays.</summary>
    public const string HolidaysFormat = "The next holidays are below.";

    /// <summary>No coming holidays.</summary>
    public const string NoHolidays = "There are no more holidays this year.";

    /// <summary>A holiday's date.</summary>
    public const string HolidayDateFormat = "{0:ddd, dd MMM yyyy}";

    /// <summary>Instructions for Claude; {0} is today's date.</summary>
    public const string ClaudeSystemPromptFormat =
        "You are the assistant inside Workora, an HR app. The person asking is signed in; the tools return their own data and their company's, " +
        "checked against their access. Answer only from what the tools return, and call a tool for any figure: never guess or invent one. " +
        "If no tool covers the question, or a tool says the person has no access, say so plainly and list what you can help with. " +
        "Keep answers short, in plain sentences, with no headings. Today is {0:dddd, d MMMM yyyy}.";

    /// <summary>Tool description: leave balances.</summary>
    public const string ToolLeaveBalance = "The person's leave balances this year: days allocated, used, waiting for approval and left, by leave type.";

    /// <summary>Tool description: attendance today.</summary>
    public const string ToolAttendanceToday = "The person's attendance today: check-in and check-out times and hours.";

    /// <summary>Tool description: attendance this month.</summary>
    public const string ToolAttendanceMonth = "The person's attendance this month: present, late, half, absent and leave days, and hours worked.";

    /// <summary>Tool description: latest payslip.</summary>
    public const string ToolPayslip = "The person's latest payslip: month, gross pay, deductions, net pay and payment.";

    /// <summary>Tool description: policies.</summary>
    public const string ToolPolicies = "The company's published policies, with summaries and whether the person still has to acknowledge them. Pass search to find policies about a subject.";

    /// <summary>Tool input description: policy search.</summary>
    public const string ToolPoliciesSearch = "Words to look for in policy titles and summaries, such as leave or travel. Leave out to list all.";

    /// <summary>Tool description: documents.</summary>
    public const string ToolDocuments = "The person's documents: title, whether HR checked them, and expiry.";

    /// <summary>Tool description: tasks.</summary>
    public const string ToolTasks = "Open tasks given to the person, with due dates and whether they are overdue.";

    /// <summary>Tool description: holidays.</summary>
    public const string ToolHolidays = "The company's next holidays this year.";
}
