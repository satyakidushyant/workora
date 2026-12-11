using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.QrPoints.Common;

/// <inheritdoc cref="IQrPointGate"/>
public class QrPointGate : IQrPointGate
{
    private readonly IQrPointRepository _points;
    private readonly ITenantContextSetter _scope;
    private readonly ITenantSnapshotProvider _tenants;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<QrPointGate> _logger;

    /// <summary>Initializes a new instance of the <see cref="QrPointGate"/> class.</summary>
    public QrPointGate(IQrPointRepository points, ITenantContextSetter scope, ITenantSnapshotProvider tenants, IDateTimeProvider clock,
        ILogger<QrPointGate> logger)
    {
        _points = points;
        _scope = scope;
        _tenants = tenants;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<(QrPoint? Point, string? CompanyName, string? Error)> OpenAsync(string? key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key)) return (null, null, QrPointMessages.KeyMissing);
        var prefix = QrPointKeys.PrefixOf(key);
        if (prefix == null) return (null, null, QrPointMessages.KeyInvalid);

        // The key is the only thing that says which organization this is, so the lookup runs in system scope.
        _scope.SetSystem();
        var point = await _points.GetByKeyPrefixAsync(prefix, cancellationToken);
        if (point == null || !QrPointKeys.Matches(key, point.KeyHash))
        {
            _logger.LogWarning(QrPointLogMessages.KeyRejected, prefix);
            return Refuse(null, QrPointMessages.KeyInvalid);
        }

        if (!point.IsActive) return Refuse(point, QrPointMessages.PointOff);

        var tenant = await _tenants.GetByIdAsync(point.TenantId, cancellationToken);
        var company = tenant?.Companies.FirstOrDefault(c => c.Id == point.CompanyId && c.IsActive);
        if (tenant == null || company == null || !tenant.AllowsSignIn || tenant.IsReadOnly(DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime))
            || !tenant.HasModule(ModuleCodes.Attendance))
        {
            return Refuse(point, QrPointMessages.OrganizationUnavailable);
        }

        _scope.SetTenant(new TenantContextSnapshot(tenant.Id, tenant.Uuid, tenant.Status, company.Id, company.Uuid, new[] { company.Id }));
        return (point, company.Name, null);
    }

    private (QrPoint?, string?, string?) Refuse(QrPoint? point, string reason)
    {
        if (point != null) _logger.LogWarning(QrPointLogMessages.PointRefused, point.Id, reason);
        return (null, null, reason);
    }
}
