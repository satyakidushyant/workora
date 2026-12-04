using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>One leave request, as the leave report needs it.</summary>
public sealed record ReportLeaveEntry(
    int EmployeeId,
    int CompanyId,
    string DepartmentName,
    string LeaveTypeName,
    DateOnly StartDate,
    decimal Days,
    LeaveRequestStatus Status);
