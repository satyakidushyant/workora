using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Queries;

/// <summary>Lists requests: everyone's for HR, the direct reports' for managers.</summary>
public record GetOvertimeListQuery : PagedQueryBase, IRequest<ApiResponse<OvertimePageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter (1 pending, 3 approved, 4 rejected, 5 cancelled).</summary>
    public OvertimeRequestStatus? Status { get; init; }

    /// <summary>First day (inclusive).</summary>
    public DateOnly? FromDate { get; init; }

    /// <summary>Last day (inclusive).</summary>
    public DateOnly? ToDate { get; init; }
}
