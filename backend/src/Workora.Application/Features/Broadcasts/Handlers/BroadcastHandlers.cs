using System.Globalization;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Models;
using Workora.Application.Features.Broadcasts.Commands;
using Workora.Application.Features.Broadcasts.Common;
using Workora.Application.Features.Broadcasts.DTOs;
using Workora.Application.Features.Broadcasts.Queries;
using Workora.Application.Features.Emails.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Broadcasts.Handlers;

/// <summary>
/// Platform broadcasts to TenantAdmins (FR-37.5). They run in platform scope, which sees every organization: each notification is
/// stamped with its admin's organization so it shows in that organization only, and the emails go out from Workora.
/// </summary>
public sealed class BroadcastHandlers :
    IRequestHandler<SendBroadcastCommand, ApiResponse<BroadcastDto>>,
    IRequestHandler<GetBroadcastAudienceQuery, ApiResponse<BroadcastAudienceDto>>,
    IRequestHandler<GetBroadcastsQuery, ApiResponse<PagedResult<BroadcastDto>>>
{
    private readonly IPlatformBroadcastRepository _broadcasts;
    private readonly INotificationRepository _notifications;
    private readonly IEmailOutbox _emails;
    private readonly IAppLinkBuilder _links;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="BroadcastHandlers"/> class.</summary>
    public BroadcastHandlers(IPlatformBroadcastRepository broadcasts, INotificationRepository notifications, IEmailOutbox emails,
        IAppLinkBuilder links, IUserRepository users, ICurrentUserService currentUser, ITenantContext tenant, IUnitOfWork unitOfWork,
        IDateTimeProvider clock)
    {
        _broadcasts = broadcasts;
        _notifications = notifications;
        _emails = emails;
        _links = links;
        _users = users;
        _currentUser = currentUser;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BroadcastDto>> Handle(SendBroadcastCommand request, CancellationToken cancellationToken)
    {
        if (_tenant.IsSupportMode || _tenant.HasTenant) return ApiResponse<BroadcastDto>.Fail(BroadcastMessages.LeaveSupportMode);

        var (tenants, error) = await TenantsAsync(request.AllOrganizations, request.OrganizationUuids, cancellationToken);
        if (tenants == null) return ApiResponse<BroadcastDto>.Fail(error!);
        var admins = await _broadcasts.GetTenantAdminsAsync(tenants.Select(t => t.Id).ToList(), cancellationToken);
        if (admins.Count == 0) return ApiResponse<BroadcastDto>.Fail(BroadcastMessages.NoAdmins);

        var now = _clock.UtcNow;
        var title = BroadcastRules.NotificationTitle(request.Kind, request.Title);
        var type = BroadcastRules.NotificationTypeOf(request.Kind);
        foreach (var admin in admins)
        {
            var notification = Notification.Create(admin.UserId, title, request.Message, type, null, now);
            notification.AssignTenant(admin.TenantId);
            await _notifications.AddAsync(notification, cancellationToken);
        }

        var emails = 0;
        if (request.SendEmail)
        {
            var link = _links.App("/app");
            foreach (var admin in admins.Where(a => a.Email != null))
            {
                await _emails.QueueAsync(new EmailDraft(EmailKind.PlatformBroadcast, admin.Email!, admin.Name, null, new Dictionary<string, string>
                {
                    ["name"] = admin.Name,
                    ["title"] = title,
                    ["message"] = request.Message.Trim(),
                    ["link"] = link,
                }), cancellationToken);
                emails++;
            }
        }

        var sender = _currentUser.UserId is Guid uuid ? await _users.GetByUuidAsync(uuid, cancellationToken) : null;
        var reached = admins.Select(a => a.TenantId).Distinct().ToList();
        var broadcast = PlatformBroadcast.Send(request.Title, request.Message, request.Kind, request.AllOrganizations, reached, request.SendEmail,
            admins.Count, emails, sender?.Id, sender == null ? string.Empty : $"{sender.FirstName} {sender.LastName}", now);
        await _broadcasts.AddAsync(broadcast, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var organizations = tenants.ToDictionary(t => t.Id, t => new BroadcastOrganizationDto(t.Uuid, t.Name));
        return ApiResponse<BroadcastDto>.Success(BroadcastDto.From(broadcast, organizations),
            string.Format(CultureInfo.InvariantCulture, BroadcastMessages.SentFormat, admins.Count, reached.Count));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BroadcastAudienceDto>> Handle(GetBroadcastAudienceQuery request, CancellationToken cancellationToken)
    {
        var (tenants, error) = await TenantsAsync(request.AllOrganizations, request.OrganizationUuids, cancellationToken);
        if (tenants == null) return ApiResponse<BroadcastAudienceDto>.Fail(error!);
        var admins = await _broadcasts.GetTenantAdminsAsync(tenants.Select(t => t.Id).ToList(), cancellationToken);
        var reached = admins.Select(a => a.TenantId).Distinct().Count();
        return ApiResponse<BroadcastAudienceDto>.Success(new BroadcastAudienceDto(reached, admins.Count, admins.Count(a => a.Email != null),
            tenants.Count - reached));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResult<BroadcastDto>>> Handle(GetBroadcastsQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await _broadcasts.GetPagedAsync(request.PageNumber, request.PageSize, cancellationToken);
        var organizations = (await _broadcasts.GetTenantNamesAsync(items.SelectMany(b => b.TenantIds).Distinct().ToList(), cancellationToken))
            .ToDictionary(t => t.Key, t => new BroadcastOrganizationDto(t.Value.Uuid, t.Value.Name));
        var page = new PagedResult<BroadcastDto>(items.Select(b => BroadcastDto.From(b, organizations)).ToList(), total, request.PageNumber, request.PageSize);
        return ApiResponse<PagedResult<BroadcastDto>>.Success(page, BroadcastMessages.Loaded);
    }

    /// <summary>The organizations to reach; every chosen one must still be on Workora.</summary>
    private async Task<(List<BroadcastTenant>? Tenants, string? Error)> TenantsAsync(bool all, IReadOnlyList<Guid>? uuids,
        CancellationToken cancellationToken)
    {
        var chosen = BroadcastRules.Chosen(all, uuids);
        var tenants = await _broadcasts.GetTenantsAsync(chosen, cancellationToken);
        if (chosen != null && tenants.Count != chosen.Count) return (null, BroadcastMessages.UnknownOrganizations);
        return (tenants, null);
    }
}
