namespace Workora.Domain.Interfaces;

/// <summary>Days of one leave type allocated to the people a report covers.</summary>
public sealed record ReportLeaveAllocationEntry(int CompanyId, string LeaveTypeName, decimal AllocatedDays);
