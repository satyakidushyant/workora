using MediatR;
using Workora.Application.Features.Employees.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Employees.Commands;

/// <summary>
/// Command to promote an employee to a new designation.
/// </summary>
public record PromoteEmployeeCommand(
    Guid Id,
    Guid NewDesignationId,
    decimal? NewBasicSalary = null,
    string? Remarks = null) : IRequest<ApiResponse<EmployeeDto>>;
