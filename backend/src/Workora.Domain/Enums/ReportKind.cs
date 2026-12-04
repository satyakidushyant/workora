namespace Workora.Domain.Enums;

/// <summary>A standard report (FR-36.2).</summary>
public enum ReportKind
{
    /// <summary>People in place now, by group, and a 12-month trend.</summary>
    Headcount = 1,

    /// <summary>Leavers and the attrition rate of a year.</summary>
    Attrition = 2,

    /// <summary>Leave taken against leave allocated in a year.</summary>
    Leave = 3,

    /// <summary>Attendance of a month.</summary>
    Attendance = 4,

    /// <summary>Payroll cost of recent months.</summary>
    Payroll = 5
}
