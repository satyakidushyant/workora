namespace Workora.Application.Features.Leave.DTOs;

/// <summary>
/// Data transfer object for an employee's leave balance.
/// </summary>
public class LeaveBalanceDto
{
    public Guid? Id { get; set; }
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;
    public string LeaveTypeCode { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal AllocatedDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingDays { get; set; }
    public decimal AvailableDays { get; set; }

    /// <summary>
    /// Unused days brought from the previous year (included in the allocation).
    /// </summary>
    public decimal CarriedForwardDays { get; set; }

    /// <summary>Days paid out instead of taken this year (part of the used days).</summary>
    public decimal EncashedDays { get; set; }

    /// <summary>The leave year's name: "2026", or "2026-27" when it follows a financial year.</summary>
    public string YearName { get; set; } = string.Empty;

    /// <summary>The month (1-12) the company's leave years start in.</summary>
    public int YearStartMonth { get; set; } = 1;

    public LeaveBalanceDto() { }

    public LeaveBalanceDto(
        Guid? id,
        Guid employeeId,
        Guid leaveTypeId,
        string leaveTypeName,
        string leaveTypeCode,
        int year,
        decimal allocatedDays,
        decimal usedDays,
        decimal pendingDays,
        decimal availableDays)
    {
        Id = id;
        EmployeeId = employeeId;
        LeaveTypeId = leaveTypeId;
        LeaveTypeName = leaveTypeName;
        LeaveTypeCode = leaveTypeCode;
        Year = year;
        AllocatedDays = allocatedDays;
        UsedDays = usedDays;
        PendingDays = pendingDays;
        AvailableDays = availableDays;
    }
}
