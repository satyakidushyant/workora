using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Handlers;

/// <summary>
/// Handler for the <see cref="ChangePasswordCommand"/>. Verifies old password and updates it.
/// </summary>
public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, ApiResponse<ChangePasswordResponseDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChangePasswordCommandHandler"/> class.
    /// </summary>
    public ChangePasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Handles the change password request.
    /// </summary>
    /// <param name="request">The change password command.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A DTO containing the response message.</returns>
    public async Task<ApiResponse<ChangePasswordResponseDto>> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        // Always the signed-in user: the account is never taken from the request body.
        var user = _currentUserService.UserId.HasValue
            ? await _userRepository.GetByUuidAsync(_currentUserService.UserId.Value, cancellationToken)
            : null;
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedException(ResponseMessage.UserNotFound.GetDescription());
        }

        if (!_passwordHasher.VerifyPassword(request.OldPassword, user.PasswordHash))
        {
            // A wrong current password is a form error, not a lost session (401 would sign the user out).
            var message = ResponseMessage.IncorrectOldPassword.GetDescription();
            return ApiResponse<ChangePasswordResponseDto>.Fail(message, [new FieldError("OldPassword", message)]);
        }

        user.UpdatePassword(_passwordHasher.HashPassword(request.NewPassword));
        _userRepository.Update(user);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<ChangePasswordResponseDto>.Success(new ChangePasswordResponseDto(ResponseMessage.Success.GetDescription()));
    }
}
