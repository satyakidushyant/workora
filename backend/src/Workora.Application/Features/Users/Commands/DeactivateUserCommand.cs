using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Commands;

/// <summary>
/// Command to deactivate a user account.
/// </summary>
/// <param name="Id">The ID of the user to deactivate.</param>
public record DeactivateUserCommand(Guid Id) : IRequest<ApiResponse<bool>>;
