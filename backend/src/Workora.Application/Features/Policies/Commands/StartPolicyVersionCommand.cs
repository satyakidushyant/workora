using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>Starts the next version of a published policy as a draft, copied from the version in force.</summary>
public record StartPolicyVersionCommand(Guid Id) : IRequest<ApiResponse<PolicyDetailDto>>;
