namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Words the assistant's built-in matching looks for in a question. Strong words weigh more than weak ones.
/// </summary>
public static class AssistantKeywords
{
    /// <summary>Words asking what the assistant can do.</summary>
    public static readonly string[] Help = ["help", "hi", "hello", "hey", "what can you do", "what can i ask"];

    /// <summary>Strong words for leave balances.</summary>
    public static readonly string[] LeaveStrong = ["leave", "leaves", "vacation", "time off", "days off", "pto"];

    /// <summary>Weak words for leave balances.</summary>
    public static readonly string[] LeaveWeak = ["balance", "remaining", "left", "casual", "sick", "earned", "privilege"];

    /// <summary>Strong words for today's attendance.</summary>
    public static readonly string[] TodayStrong = ["today", "check in", "checked in", "check-in", "checkin", "punch", "punched", "clock in", "clocked in"];

    /// <summary>Strong words for this month's attendance.</summary>
    public static readonly string[] MonthStrong = ["this month", "month", "monthly"];

    /// <summary>Weak words for either kind of attendance.</summary>
    public static readonly string[] AttendanceWeak = ["attendance", "present", "absent", "late", "hours", "worked", "work"];

    /// <summary>Strong words for payslips.</summary>
    public static readonly string[] PayslipStrong = ["payslip", "payslips", "pay slip", "salary", "net pay", "take home", "take-home", "wage", "wages"];

    /// <summary>Weak words for payslips.</summary>
    public static readonly string[] PayslipWeak = ["pay", "paid", "deduction", "deductions", "gross"];

    /// <summary>Strong words for policies; they outweigh every other topic.</summary>
    public static readonly string[] PolicyStrong = ["policy", "policies", "handbook", "rule", "rules", "guideline", "guidelines", "code of conduct"];

    /// <summary>Strong words for documents.</summary>
    public static readonly string[] DocumentStrong = ["document", "documents", "docs", "passport", "certificate", "certificates", "id proof"];

    /// <summary>Weak words for documents.</summary>
    public static readonly string[] DocumentWeak = ["upload", "uploaded", "expire", "expiry", "expiring", "verified"];

    /// <summary>Strong words for tasks.</summary>
    public static readonly string[] TaskStrong = ["task", "tasks", "to do", "todo", "to-do", "assignment", "assignments"];

    /// <summary>Weak words for tasks.</summary>
    public static readonly string[] TaskWeak = ["overdue", "deadline", "deadlines", "assigned", "due"];

    /// <summary>Strong words for holidays.</summary>
    public static readonly string[] HolidayStrong = ["holiday", "holidays", "festival", "festivals", "day off"];

    /// <summary>Words dropped from a question before it is used as a policy search.</summary>
    public static readonly string[] SearchStopWords =
    [
        "a", "an", "the", "our", "my", "me", "i", "we", "you", "is", "are", "was", "be", "do", "does", "can", "could", "would", "should", "will",
        "what", "whats", "which", "where", "when", "how", "who", "why", "about", "on", "for", "of", "to", "in", "at", "by", "with", "and", "or",
        "show", "tell", "find", "give", "get", "list", "see", "view", "read", "explain", "say", "says", "there", "any", "all", "some", "please",
        "company", "companys", "office", "workora", "current", "latest", "new", "it", "this", "that", "these", "those", "have", "has", "need",
        "policy", "policies", "handbook", "rule", "rules", "guideline", "guidelines"
    ];
}
