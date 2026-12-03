using MediatR;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Domain.Entities;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Commands;

/// <summary>
/// Command for logging out a user by revoking all their refresh tokens.
/// </summary>
/// <param name="RefreshToken">The active refresh token to be revoked.</param>
public record LogoutCommand(string RefreshToken) : IRequest<ApiResponse<LogoutResponseDto>>;
