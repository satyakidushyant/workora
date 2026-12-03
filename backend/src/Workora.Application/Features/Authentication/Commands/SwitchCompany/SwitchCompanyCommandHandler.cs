using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Authentication.Commands.RefreshToken;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Domain.Enums;
using Workora.Domain.Extensions;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Commands.SwitchCompany;

/// <summary>
/// Handler for <see cref="SwitchCompanyCommand"/>. Checks that the refresh token belongs to the signed-in user,
/// then refreshes the session with the requested company (which must be one the user may use).
/// </summary>
public class SwitchCompanyCommandHandler : IRequestHandler<SwitchCompanyCommand, ApiResponse<AuthResultDto>>
{
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenService _tokenService;
    private readonly ISender _sender;

    /// <summary>
    /// Initializes a new instance of the <see cref="SwitchCompanyCommandHandler"/> class.
    /// </summary>
    public SwitchCompanyCommandHandler(
        ICurrentUserService currentUser,
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        ITokenService tokenService,
        ISender sender)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _tokenService = tokenService;
        _sender = sender;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuthResultDto>> Handle(SwitchCompanyCommand request, CancellationToken cancellationToken)
    {
        var userUuid = _currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var user = await _userRepository.GetByUuidAsync(userUuid, cancellationToken)
                   ?? throw new UnauthorizedException(ResponseMessage.UserNotFound.GetDescription());

        var token = await _refreshTokenRepository.GetByTokenHashAsync(_tokenService.HashToken(request.RefreshToken), cancellationToken);
        if (token == null || !token.IsActiveToken || token.UserId != user.Id)
        {
            throw new UnauthorizedException(ResponseMessage.InvalidToken.GetDescription());
        }

        return await _sender.Send(new RefreshTokenCommand(request.RefreshToken, request.CompanyUuid, RequireCompany: true), cancellationToken);
    }
}
