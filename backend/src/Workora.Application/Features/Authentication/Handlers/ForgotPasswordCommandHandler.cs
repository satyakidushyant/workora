using System.Security.Cryptography;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Authentication.Commands;
using Workora.Application.Features.Authentication.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Authentication.Handlers;

/// <summary>
/// Handler for the <see cref="ForgotPasswordCommand"/>. Prepares the reset token and triggers a domain event.
/// </summary>
public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, ApiResponse<ForgotPasswordResponseDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenRepository _resetTokenRepository;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContextSetter _tenantContext;
    private readonly IAppLinkBuilder _links;

    /// <summary>
    /// Initializes a new instance of the <see cref="ForgotPasswordCommandHandler"/> class.
    /// </summary>
    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository resetTokenRepository,
        ITokenService tokenService,
        IUnitOfWork unitOfWork,
        ITenantContextSetter tenantContext,
        IAppLinkBuilder links)
    {
        _tenantContext = tenantContext;
        _links = links;
        _userRepository = userRepository;
        _resetTokenRepository = resetTokenRepository;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Handles the forgot password request.
    /// </summary>
    /// <param name="request">The forgot password command.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A DTO containing the response message.</returns>
    public async Task<ApiResponse<ForgotPasswordResponseDto>> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        // Anonymous endpoint: no tenant is known until the user is found (emails are globally unique).
        _tenantContext.SetSystem();

        var user = await _userRepository.GetByEmailAsync(EmailAddress.Create(request.Email), cancellationToken);
        if (user == null || !user.IsActive)
        {
            // For security, don't reveal that the user does not exist
            return ApiResponse<ForgotPasswordResponseDto>.Success(new ForgotPasswordResponseDto(CommonMessages.Success));
        }

        var resetTokenRaw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var resetTokenHash = _tokenService.HashToken(resetTokenRaw);

        // Normally you'd construct the link from appsettings/config
        // Workora staff (no organization) reset their password in the admin app.
        var resetLink = user.TenantId == null
            ? _links.AdminResetPassword(resetTokenRaw, user.Email.Value)
            : _links.ResetPassword(resetTokenRaw, user.Email.Value);

        var resetTokenEntity = PasswordResetToken.Create(
            user.Id,
            resetTokenHash,
            DateTimeOffset.UtcNow.AddMinutes(30),
            user.Email.Value,
            resetLink
        );

        if (user.TenantId is { } userTenantId)
        {
            resetTokenEntity.AssignTenant(userTenantId);
        }

        await _resetTokenRepository.AddAsync(resetTokenEntity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<ForgotPasswordResponseDto>.Success(new ForgotPasswordResponseDto(CommonMessages.Success));
    }
}
