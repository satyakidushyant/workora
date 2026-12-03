using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Performance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Queries;

/// <summary>Reviews the caller may see (their reports', or all for HR).</summary>
public record GetAppraisalsQuery : PagedQueryBase, IRequest<ApiResponse<AppraisalPageDto>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>One cycle.</summary>
    public int? CycleId { get; init; }

    /// <summary>One status.</summary>
    public AppraisalStatus? Status { get; init; }
}
