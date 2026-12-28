using MediatR;
using Workora.Application.Features.Policies.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>The signed-in employee acknowledges the version in force, which must be the one they read.</summary>
public record AcknowledgePolicyCommand(Guid Id, int VersionNumber) : IRequest<ApiResponse<PolicyDetailDto>>;
