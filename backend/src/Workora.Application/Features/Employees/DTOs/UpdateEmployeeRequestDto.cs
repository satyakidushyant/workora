using Workora.Domain.Enums;

namespace Workora.Application.Features.Employees.DTOs;

/// <summary>
/// Request payload for updating an employee's profile by HR/Admin.
/// </summary>
public record UpdateEmployeeRequestDto(
    string FirstName,
    string LastName,
    string? Phone,
    DateOnly DateOfBirth,
    Gender Gender,
    MaritalStatus MaritalStatus,
    Guid? ManagerId,
    string? Address);
