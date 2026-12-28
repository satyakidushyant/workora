using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Queries;

/// <summary>Who acknowledged the version in force and who has not (FR-35.3).</summary>
public record GetPolicyAcknowledgmentsQuery : PagedQueryBase, IRequest<ApiResponse<PolicyAcknowledgmentPageDto>>
{
    /// <summary>The policy (from the route).</summary>
    public Guid Id { get; init; }

    /// <summary>Only those who acknowledged, or only those who have not.</summary>
    public PolicyAcknowledgmentFilter? Filter { get; init; }

    /// <summary>Only this department.</summary>
    public Guid? DepartmentId { get; init; }
}
