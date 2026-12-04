using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Queries;

/// <summary>The company's policies: every one for HR, the published ones for everyone else.</summary>
public record GetPoliciesQuery : PagedQueryBase, IRequest<ApiResponse<PolicyPageDto>>
{
    /// <summary>Only this status (HR).</summary>
    public PolicyStatus? Status { get; init; }

    /// <summary>Only this category.</summary>
    public PolicyCategory? Category { get; init; }

    /// <summary>Only policies waiting for the caller's acknowledgment.</summary>
    public bool ToAcknowledge { get; init; }
}
