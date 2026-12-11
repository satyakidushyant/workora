namespace Workora.Application.Features.Shifts.DTOs;

/// <summary>
/// One shift assignment shown in the monthly roster.
/// </summary>
public class EmployeeRosterDto
{
    /// <summary>Assignment id.</summary>
    public int AssignmentId { get; set; }

    /// <summary>Employee id.</summary>
    public int EmployeeId { get; set; }

    /// <summary>Employee uuid, used in links.</summary>
    public Guid EmployeeUuid { get; set; }

    /// <summary>Employee code.</summary>
    public string EmployeeCode { get; set; } = string.Empty;

    /// <summary>Employee full name.</summary>
    public string EmployeeName { get; set; } = string.Empty;

    /// <summary>Employee's department.</summary>
    public string? DepartmentName { get; set; }

    /// <summary>Shift id.</summary>
    public Guid ShiftId { get; set; }

    /// <summary>Shift name.</summary>
    public string ShiftName { get; set; } = string.Empty;

    /// <summary>Shift code.</summary>
    public string ShiftCode { get; set; } = string.Empty;

    /// <summary>Shift start time.</summary>
    public TimeOnly StartTime { get; set; }

    /// <summary>Shift end time.</summary>
    public TimeOnly EndTime { get; set; }

    /// <summary>Whether the shift ends the next day.</summary>
    public bool SpansMidnight { get; set; }

    /// <summary>First day of the assignment.</summary>
    public DateOnly EffectiveFrom { get; set; }

    /// <summary>Last day of the assignment, or null when open-ended.</summary>
    public DateOnly? EffectiveTo { get; set; }
}
