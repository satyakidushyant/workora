using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>Deletes a policy that was never published.</summary>
public record DeletePolicyCommand(int Id) : IRequest<ApiResponse<bool>>;
