using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.QrPoints.Common;
using Workora.Application.Features.QrPoints.DTOs;
using Workora.Application.Features.QrPoints.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.QrPoints.Handlers;

/// <summary>The active company's QR points, and the code a gate screen shows (FR-17.6).</summary>
public class QrPointQueryHandlers :
    IRequestHandler<GetQrPointsQuery, ApiResponse<List<QrPointDto>>>,
    IRequestHandler<GetQrDisplayCodeQuery, ApiResponse<QrDisplayCodeDto>>
{
    private readonly IQrPointRepository _points;
    private readonly IQrPointGate _gate;
    private readonly IQrCodeKeys _keys;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="QrPointQueryHandlers"/> class.</summary>
    public QrPointQueryHandlers(IQrPointRepository points, IQrPointGate gate, IQrCodeKeys keys, ITenantContext tenant, IDateTimeProvider clock)
    {
        _points = points;
        _gate = gate;
        _keys = keys;
        _tenant = tenant;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<List<QrPointDto>>> Handle(GetQrPointsQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.ResolveCompanyId() is not int companyId || companyId <= 0) return ApiResponse<List<QrPointDto>>.Fail(QrPointMessages.NoCompany);
        var points = await _points.ListAsync(companyId, cancellationToken);
        var used = points.Count == 0
            ? new Dictionary<int, DateTimeOffset>()
            : await _points.LastUsedAsync(points.Select(p => p.Id).ToList(), cancellationToken);
        return ApiResponse<List<QrPointDto>>.Success(points.Select(p => QrPointDto.From(p, used.TryGetValue(p.Id, out var at) ? at : null)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<QrDisplayCodeDto>> Handle(GetQrDisplayCodeQuery request, CancellationToken cancellationToken)
    {
        var (point, company, error) = await _gate.OpenAsync(request.Key, cancellationToken);
        if (point == null) return ApiResponse<QrDisplayCodeDto>.Fail(error!);

        var now = _clock.UtcNow;
        var window = QrCodes.WindowOf(now);
        var code = QrCodes.Make(point.Uuid, window, _keys.KeyFor(point.Uuid, point.KeyVersion));
        var expiresAt = QrCodes.EndOf(window);

        // Ask again when the code changes, and at least every few seconds so a turned-off point or a new link shows soon.
        var refresh = Math.Clamp((int)Math.Ceiling((expiresAt - now).TotalSeconds), 1, QrPointLimits.DisplayRefreshSeconds);
        return ApiResponse<QrDisplayCodeDto>.Success(new QrDisplayCodeDto(point.Name, point.Branch?.Name, company!, code, expiresAt, refresh));
    }
}
