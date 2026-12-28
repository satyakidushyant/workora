using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Queries;

/// <summary>One policy in full.</summary>
public record GetPolicyQuery(Guid Id) : IRequest<ApiResponse<PolicyDetailDto>>;
