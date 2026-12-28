using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Push.Commands;
using Workora.Application.Features.Push.Common;
using Workora.Application.Features.Push.DTOs;
using Workora.Application.Features.Push.Queries;
using Workora.Application.Features.SystemSettings.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Push.Handlers;

/// <summary>A person's devices for push notifications (FR-37.2).</summary>
public class PushHandlers :
    IRequestHandler<GetPushConfigQuery, ApiResponse<PushConfigDto>>,
    IRequestHandler<GetMyPushDevicesQuery, ApiResponse<IReadOnlyList<PushDeviceDto>>>,
    IRequestHandler<SubscribePushCommand, ApiResponse<PushDeviceDto>>,
    IRequestHandler<RemovePushDeviceCommand, ApiResponse<bool>>,
    IRequestHandler<UnsubscribePushCommand, ApiResponse<bool>>,
    IRequestHandler<SendTestPushCommand, ApiResponse<int>>
{
    private readonly IPushSubscriptionRepository _devices;
    private readonly IPushSender _sender;
    private readonly IPushQueue _queue;
    private readonly IUserRepository _users;
    private readonly ICurrentUserService _currentUser;
    private readonly ICompanySettings _settings;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _clock;

    public PushHandlers(IPushSubscriptionRepository devices, IPushSender sender, IPushQueue queue, IUserRepository users, ICurrentUserService currentUser,
        ICompanySettings settings, ITenantContext tenant, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    {
        _devices = devices;
        _sender = sender;
        _queue = queue;
        _users = users;
        _currentUser = currentUser;
        _settings = settings;
        _tenant = tenant;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    private async Task<int?> MeAsync(CancellationToken cancellationToken) =>
        _currentUser.UserId is Guid uuid ? (await _users.GetByUuidAsync(uuid, cancellationToken))?.Id : null;

    public async Task<ApiResponse<PushConfigDto>> Handle(GetPushConfigQuery request, CancellationToken cancellationToken)
    {
        var companyOn = _tenant.ResolveCompanyId() is not int id || id <= 0
            || await _settings.GetAsync(id, CompanySettingCatalog.PushNotifications, cancellationToken) == 1m;
        return ApiResponse<PushConfigDto>.Success(new PushConfigDto(_sender.IsConfigured, companyOn, _sender.PublicKey));
    }

    public async Task<ApiResponse<IReadOnlyList<PushDeviceDto>>> Handle(GetMyPushDevicesQuery request, CancellationToken cancellationToken)
    {
        if (await MeAsync(cancellationToken) is not int me) return ApiResponse<IReadOnlyList<PushDeviceDto>>.Fail(CommonMessages.Unauthorized);
        var devices = await _devices.ListForUserAsync(me, cancellationToken);
        return ApiResponse<IReadOnlyList<PushDeviceDto>>.Success(devices.Select(PushDeviceDto.From).ToList());
    }

    public async Task<ApiResponse<PushDeviceDto>> Handle(SubscribePushCommand request, CancellationToken cancellationToken)
    {
        if (await MeAsync(cancellationToken) is not int me) return ApiResponse<PushDeviceDto>.Fail(CommonMessages.Unauthorized);
        if (!_sender.IsConfigured) return ApiResponse<PushDeviceDto>.Fail(PushMessages.NotSetUp);
        if (!_sender.AcceptsEndpoint(request.Endpoint)) return ApiResponse<PushDeviceDto>.Fail(PushMessages.EndpointNotAllowed);

        var endpoint = request.Endpoint!.Trim();
        var now = _clock.UtcNow;
        PushSubscription? mine = null;
        foreach (var row in await _devices.GetByEndpointAsync(endpoint, cancellationToken))
        {
            // A browser belongs to whoever turned push on in it last: someone else signed in on it before gets nothing more there.
            if (row.UserId == me) mine = row;
            else _devices.Remove(row);
        }

        if (mine != null)
        {
            mine.Renew(request.P256dh!, request.Auth!, request.Label, now);
        }
        else
        {
            if ((await _devices.ListForUserAsync(me, cancellationToken)).Count >= PushLimits.MaxDevicesPerUser)
                return ApiResponse<PushDeviceDto>.Fail(string.Format(PushMessages.TooManyDevicesFormat, PushLimits.MaxDevicesPerUser));
            mine = PushSubscription.Create(me, endpoint, request.P256dh!, request.Auth!, request.Label, now);
            await _devices.AddAsync(mine, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<PushDeviceDto>.Success(PushDeviceDto.From(mine), PushMessages.Subscribed);
    }

    public async Task<ApiResponse<bool>> Handle(RemovePushDeviceCommand request, CancellationToken cancellationToken)
    {
        if (await MeAsync(cancellationToken) is not int me) return ApiResponse<bool>.Fail(CommonMessages.Unauthorized);
        var device = (await _devices.ListForUserAsync(me, cancellationToken)).FirstOrDefault(d => d.Uuid == request.Id);
        if (device == null) return ApiResponse<bool>.Fail(PushMessages.NotFound);
        _devices.Remove(device);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(true, PushMessages.Unsubscribed);
    }

    public async Task<ApiResponse<bool>> Handle(UnsubscribePushCommand request, CancellationToken cancellationToken)
    {
        if (await MeAsync(cancellationToken) is not int me) return ApiResponse<bool>.Fail(CommonMessages.Unauthorized);
        var rows = (await _devices.GetByEndpointAsync(request.Endpoint!.Trim(), cancellationToken)).Where(r => r.UserId == me).ToList();
        foreach (var row in rows) _devices.Remove(row);
        if (rows.Count > 0) await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<bool>.Success(rows.Count > 0, PushMessages.Unsubscribed);
    }

    public async Task<ApiResponse<int>> Handle(SendTestPushCommand request, CancellationToken cancellationToken)
    {
        if (await MeAsync(cancellationToken) is not int me) return ApiResponse<int>.Fail(CommonMessages.Unauthorized);
        if (!_sender.IsConfigured) return ApiResponse<int>.Fail(PushMessages.NotSetUp);
        var devices = await _devices.ListForUserAsync(me, cancellationToken);
        if (devices.Count == 0) return ApiResponse<int>.Fail(PushMessages.NoDevices);

        _queue.Enqueue(new PushJob(devices.Select(d => new PushTarget(d.Id, d.Endpoint, d.P256dh, d.Auth)).ToList(),
            PushPayload.Create(PushMessages.TestTitle, PushMessages.TestBody, "/app/notifications", "test")));
        return ApiResponse<int>.Success(devices.Count, string.Format(PushMessages.TestSentFormat, devices.Count));
    }
}
