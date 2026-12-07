using MediatR;
using Workora.Application.Features.CompanyMoves.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.CompanyMoves.Commands;

/// <summary>
/// Moves an employee of the active company to another company of the tenant: this record ends the day before
/// <see cref="MoveDate"/> and a new record (new employee code) starts on it, linked to this one.
/// </summary>
public sealed record MoveEmployeeToCompanyCommand(int EmployeeId, int TargetCompanyId, DateOnly MoveDate, int DepartmentId, int DesignationId,
    int BranchId, int? ManagerId, int? SalaryStructureId, decimal? BaseSalary, string? Reason) : IRequest<ApiResponse<CompanyMoveResultDto>>;

/// <summary>The body of <c>POST /employees/{id}/move-company</c>.</summary>
public sealed record MoveEmployeeToCompanyRequest(int TargetCompanyId, DateOnly MoveDate, int DepartmentId, int DesignationId, int BranchId,
    int? ManagerId, int? SalaryStructureId, decimal? BaseSalary, string? Reason);
