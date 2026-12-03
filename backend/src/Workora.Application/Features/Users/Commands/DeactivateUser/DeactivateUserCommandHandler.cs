using Workora.Application.Common.Tenancy;
using MediatR;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

using Workora.Application.Features.Users.DTOs;
namespace Workora.Application.Features.Users.Commands.DeactivateUser;

/// <summary>
/// Handler for <see cref="DeactivateUserCommand"/>.
/// </summary>
public class DeactivateUserCommandHandler : IRequestHandler<DeactivateUserCommand, ApiResponse<bool>>
{
    private readonly IUserRepository _userRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="DeactivateUserCommandHandler"/> class.
    /// </summary>
    /// <param name="userRepository">The user repository.</param>
    public DeactivateUserCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.Id, cancellationToken);
        if (user == null)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.UserNotFound.GetDescription());
        }

        var hasOtherAdmin = await _userRepository.HasOtherSuperAdminAsync(user.Id, cancellationToken);
        if (!hasOtherAdmin)
        {
            return ApiResponse<bool>.Fail(ResponseMessage.CannotDeactivateSoleUser.GetDescription());
        }

        await TenantAdminGuard.EnsureNotLastAdminAsync(user, _userRepository, cancellationToken);

        user.Deactivate();
        _userRepository.Update(user);

        return ApiResponse<bool>.Success(true);
    }
}
