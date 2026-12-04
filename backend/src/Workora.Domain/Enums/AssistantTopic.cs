namespace Workora.Domain.Enums;

/// <summary>What a question to the assistant is about (FR-36.1, FR-36.5).</summary>
public enum AssistantTopic
{
    /// <summary>The caller's leave balances this year.</summary>
    LeaveBalance = 1,

    /// <summary>The caller's attendance today.</summary>
    AttendanceToday = 2,

    /// <summary>The caller's attendance this month.</summary>
    AttendanceMonth = 3,

    /// <summary>The caller's latest payslip.</summary>
    Payslip = 4,

    /// <summary>The company's published policies.</summary>
    Policies = 5,

    /// <summary>The caller's documents.</summary>
    Documents = 6,

    /// <summary>Tasks given to the caller.</summary>
    Tasks = 7,

    /// <summary>The company's coming holidays.</summary>
    Holidays = 8
}
