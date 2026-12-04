using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>How many attendance days of one status a department had.</summary>
public sealed record ReportAttendanceEntry(int CompanyId, string DepartmentName, AttendanceStatus Status, int Days);
