using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Commands;

/// <summary>Unlocks an account locked after wrong passwords and clears its count of failed attempts.</summary>
/// <param name="Id">The user.</param>
public record UnlockUserCommand(Guid Id) : IRequest<ApiResponse<bool>>;
