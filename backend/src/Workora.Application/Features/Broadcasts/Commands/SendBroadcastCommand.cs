using MediatR;
using Workora.Application.Features.Broadcasts.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Broadcasts.Commands;

/// <summary>
/// Sends a notice to the TenantAdmins of every organization or of the chosen ones (FR-37.5): an in-app notification each and, when
/// <paramref name="SendEmail"/>, an email from Workora.
/// </summary>
public sealed record SendBroadcastCommand(string Title, string Message, BroadcastKind Kind, bool AllOrganizations,
    IReadOnlyList<Guid>? OrganizationUuids, bool SendEmail = true) : IRequest<ApiResponse<BroadcastDto>>;

