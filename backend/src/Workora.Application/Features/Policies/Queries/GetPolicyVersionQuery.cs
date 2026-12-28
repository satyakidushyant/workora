using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Queries;

/// <summary>One version of a policy with its text (published versions; the draft for HR).</summary>
public record GetPolicyVersionQuery(Guid Id, Guid VersionId) : IRequest<ApiResponse<PolicyVersionDto>>;
