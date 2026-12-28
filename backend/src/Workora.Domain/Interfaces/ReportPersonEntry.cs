using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>One employee, as the people reports need them.</summary>
public sealed record ReportPersonEntry(
    int Id,
    Guid Uuid,
    int CompanyId,
    string FirstName,
    string LastName,
    string EmployeeCode,
    string DepartmentName,
    string BranchName,
    Gender Gender,
    EmploymentType EmploymentType,
    EmploymentStatus Status,
    DateOnly HireDate,
    DateOnly? TerminationDate,
    string? TerminationReason,
    DateTimeOffset? UpdatedAt);
