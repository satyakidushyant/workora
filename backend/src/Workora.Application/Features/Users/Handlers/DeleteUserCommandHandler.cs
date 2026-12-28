using MediatR;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Users.Commands;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>
/// Handler for <see cref="DeleteUserCommand"/>.
/// </summary>
public class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, ApiResponse<bool>>
{
    private readonly IUserRepository _userRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteUserCommandHandler"/> class.
    /// </summary>
    /// <param name="userRepository">The user repository.</param>
    public DeleteUserCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUuidAsync(request.Id, cancellationToken);
        if (user == null)
        {
            return ApiResponse<bool>.Fail(UserMessages.NotFound);
        }

        var hasOtherAdmin = await _userRepository.HasOtherSuperAdminAsync(user.Id, cancellationToken);
        if (!hasOtherAdmin)
        {
            return ApiResponse<bool>.Fail(CommonMessages.CannotDeleteSoleUser);
        }

        await TenantAdminGuard.EnsureNotLastAdminAsync(user, _userRepository, cancellationToken);

        _userRepository.Remove(user);
        return ApiResponse<bool>.Success(true);
    }
}
