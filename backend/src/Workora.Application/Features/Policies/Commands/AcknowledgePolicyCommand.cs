using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Policies.Commands;

/// <summary>
/// Command for the authenticated employee to acknowledge having read a corporate policy.
/// </summary>
public record AcknowledgePolicyCommand(int Id) : IRequest<ApiResponse<bool>>;
