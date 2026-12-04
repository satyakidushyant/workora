using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Queries;

/// <summary>One version of a policy with its text (published versions; the draft for HR).</summary>
public record GetPolicyVersionQuery(int Id, int VersionId) : IRequest<ApiResponse<PolicyVersionDto>>;
