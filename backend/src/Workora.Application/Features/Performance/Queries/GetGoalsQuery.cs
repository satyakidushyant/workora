using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Performance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Queries;

/// <summary>Goals the caller may see (their reports', or all for HR).</summary>
public record GetGoalsQuery : PagedQueryBase, IRequest<ApiResponse<GoalPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public Guid? CompanyId { get; init; }

    /// <summary>One employee.</summary>
    public Guid? EmployeeId { get; init; }

    /// <summary>One status.</summary>
    public GoalStatus? Status { get; init; }
}
