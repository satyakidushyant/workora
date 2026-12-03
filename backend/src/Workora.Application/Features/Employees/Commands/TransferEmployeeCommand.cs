using AutoMapper;
using FluentValidation;
using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to transfer an employee across departments, designations, or branches.
/// </summary>
public record TransferEmployeeCommand(
    int Id,
    int DepartmentId,
    int DesignationId,
    int BranchId,
    int? ManagerId,
    string? Notes) : IRequest<ApiResponse<EmployeeDto>>;
