namespace Workora.Domain.Interfaces;

/// <summary>An employee in a policy's acknowledgment report, with when they acknowledged the version (null: not yet).</summary>
public record PolicyAcknowledgmentEntry(Guid EmployeeUuid, string FirstName, string LastName, string EmployeeCode, string? DepartmentName,
    DateTimeOffset? AcknowledgedAt);
