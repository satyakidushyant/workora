using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to update an employee profile by administrative personnel.
/// </summary>
public record UpdateEmployeeCommand(
    Guid Id,
    string FirstName,
    string LastName,
    string? Phone,
    DateOnly DateOfBirth,
    Gender Gender,
    MaritalStatus MaritalStatus,
    Guid? ManagerId,
    string? Address,
    uint? Version = null) : IRequest<ApiResponse<EmployeeDto>>;
