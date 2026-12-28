using System.Security.Cryptography;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Users.Commands;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Users.Handlers;

/// <summary>
/// Handles <see cref="SendPasswordLinkCommand"/>: a reset token for the user, whose event emails the portal link.
/// The user is read through the organization's filter, so only a user of the current organization can be reached.
/// </summary>
public sealed class SendPasswordLinkCommandHandler : IRequestHandler<SendPasswordLinkCommand, ApiResponse<bool>>
{
    private readonly IUserRepository _users;
    private readonly IPasswordResetTokenRepository _resetTokens;
    private readonly ITokenService _tokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppLinkBuilder _links;
    private readonly IDateTimeProvider _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="SendPasswordLinkCommandHandler"/> class.
    /// </summary>
    public SendPasswordLinkCommandHandler(
        IUserRepository users,
        IPasswordResetTokenRepository resetTokens,
        ITokenService tokens,
        IUnitOfWork unitOfWork,
        IAppLinkBuilder links,
        IDateTimeProvider clock)
    {
        _users = users;
        _resetTokens = resetTokens;
        _tokens = tokens;
        _unitOfWork = unitOfWork;
        _links = links;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> Handle(SendPasswordLinkCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.GetByUuidAsync(request.UserId, cancellationToken);
        if (user?.TenantId is not { } tenantId)
        {
            throw new NotFoundException(UserMessages.NotFound);
        }

        if (!user.IsActive)
        {
            return ApiResponse<bool>.Fail(UserMessages.PasswordLinkInactive);
        }

        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var link = _links.ResetPassword(raw, user.Email.Value);
        var token = PasswordResetToken.Create(user.Id, _tokens.HashToken(raw), _clock.UtcNow + SupportLimits.AdminPasswordLinkLifetime, user.Email.Value, link);
        token.AssignTenant(tenantId);
        await _resetTokens.AddAsync(token, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.Success(true, UserMessages.PasswordLinkSent);
    }
}
