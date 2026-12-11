namespace Workora.Domain.Enums;

/// <summary>
/// What a day of an employee's own attendance calendar shows. Sent to the client as a camel-case word ("present", "halfDay", ...).
/// </summary>
public enum AttendanceDayStatus
{
    /// <summary>Worked (on time or late).</summary>
    Present = 1,

    /// <summary>Worked half a day.</summary>
    HalfDay = 2,

    /// <summary>A past working day with no attendance, or one marked absent.</summary>
    Absent = 3,

    /// <summary>On approved leave.</summary>
    Leave = 4,

    /// <summary>A holiday of the employee's branch or the whole company.</summary>
    Holiday = 5,

    /// <summary>The employee's weekly day off (their roster's, else their branch's or company's).</summary>
    WeeklyOff = 6,

    /// <summary>Out on a field visit, with no attendance record.</summary>
    Field = 7,

    /// <summary>Nothing to show: a future or today's day with nothing yet, or a day outside employment.</summary>
    None = 8
}
