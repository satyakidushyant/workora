using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Commands;

/// <summary>
/// Emails a user of the organization a link to choose a new password, valid for 24 hours. Nobody else learns the
/// password, so an owner or Workora support (FR-AC.5) can help someone who never set one or forgot it.
/// </summary>
/// <param name="UserId">The user, in the current organization.</param>
public sealed record SendPasswordLinkCommand(Guid UserId) : IRequest<ApiResponse<bool>>;
