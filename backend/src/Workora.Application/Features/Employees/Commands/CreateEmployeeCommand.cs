using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to onboard a new employee into the system.
/// </summary>
public record CreateEmployeeCommand(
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
    string? Address) : IRequest<ApiResponse<EmployeeDto>>;
