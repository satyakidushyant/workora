using Workora.Domain.Enums;

namespace Workora.Application.Features.Employees.DTOs;

/// <summary>
/// Request payload for onboarding / creating an employee.
/// </summary>
public record CreateEmployeeRequestDto(
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string NationalId,
    DateOnly DateOfBirth,
    Gender Gender,
    MaritalStatus MaritalStatus,
    DateOnly HireDate,
    Guid DepartmentId,
    Guid DesignationId,
    Guid BranchId,
    Guid? ManagerId,
    EmploymentType EmploymentType,
    string? Address);
