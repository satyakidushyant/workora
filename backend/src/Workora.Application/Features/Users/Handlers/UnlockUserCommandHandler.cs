using MediatR;
using Workora.Application.Features.Users.Commands;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>Handler for <see cref="UnlockUserCommand"/>.</summary>
public class UnlockUserCommandHandler : IRequestHandler<UnlockUserCommand, ApiResponse<bool>>
{
    private readonly IUserRepository _userRepository;

    /// <summary>Initializes a new instance of the <see cref="UnlockUserCommandHandler"/> class.</summary>
    /// <param name="userRepository">The user repository.</param>
    public UnlockUserCommandHandler(IUserRepository userRepository) => _userRepository = userRepository;

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(UnlockUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUuidAsync(request.Id, cancellationToken);
        if (user == null) return ApiResponse<bool>.Fail(UserMessages.NotFound);

        user.ResetFailedLogin();
        _userRepository.Update(user);
        return ApiResponse<bool>.Success(true, UserMessages.Unlocked);
    }
}
