namespace Workora.Application.Features.Policies.DTOs;

/// <summary>An employee in the acknowledgment report; <c>AcknowledgedAt</c> is null when they have not acknowledged yet.</summary>
public record PolicyAcknowledgmentRowDto(Guid EmployeeId, string EmployeeName, string EmployeeCode, string? DepartmentName, DateTimeOffset? AcknowledgedAt);
