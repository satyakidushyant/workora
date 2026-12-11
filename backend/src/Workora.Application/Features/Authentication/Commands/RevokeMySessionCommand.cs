using MediatR;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Commands;

/// <summary>
/// Signs out one of the signed-in user's own sessions (FR-03.6): every active refresh token of the session is revoked
/// and its access token stops working. The current session may be chosen (it signs this device out).
/// </summary>
/// <param name="SessionId">The session uuid from the sessions list.</param>
public record RevokeMySessionCommand(Guid SessionId) : IRequest<ApiResponse<SignedOutSessionsDto>>;
