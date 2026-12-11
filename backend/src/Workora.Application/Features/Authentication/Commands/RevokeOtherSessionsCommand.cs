using MediatR;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Commands;

/// <summary>
/// Signs out every session of the signed-in user except the current one ("sign out other devices", FR-03.6).
/// </summary>
public record RevokeOtherSessionsCommand : IRequest<ApiResponse<SignedOutSessionsDto>>;
