using Microsoft.Extensions.Logging;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Logging;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.AttendanceDevices.Common;

/// <summary>Lets a device in by its key and scopes the request to its organization and company (FR-17.7).</summary>
public interface IDeviceGate
{
    /// <summary>The device the key belongs to, with the request now scoped to its company; or the reason it is refused.</summary>
    Task<(AttendanceDevice? Device, string? CompanyName, string? Error)> OpenAsync(string? key, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IDeviceGate"/>
public class DeviceGate : IDeviceGate
{
    private readonly IAttendanceDeviceRepository _devices;
    private readonly ITenantContextSetter _scope;
    private readonly ITenantSnapshotProvider _tenants;
    private readonly IDateTimeProvider _clock;
    private readonly ILogger<DeviceGate> _logger;

    public DeviceGate(IAttendanceDeviceRepository devices, ITenantContextSetter scope, ITenantSnapshotProvider tenants, IDateTimeProvider clock,
        ILogger<DeviceGate> logger)
    {
        _devices = devices;
        _scope = scope;
        _tenants = tenants;
        _clock = clock;
        _logger = logger;
    }

    public async Task<(AttendanceDevice? Device, string? CompanyName, string? Error)> OpenAsync(string? key,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key)) return (null, null, AttendanceDeviceMessages.KeyMissing);
        var prefix = DeviceKeys.PrefixOf(key);
        if (prefix == null) return (null, null, AttendanceDeviceMessages.KeyInvalid);

        // The key is the only thing that says which organization this is, so the lookup runs in system scope.
        _scope.SetSystem();
        var device = await _devices.GetByKeyPrefixAsync(prefix, cancellationToken);
        if (device == null || !DeviceKeys.Matches(key, device.KeyHash))
        {
            _logger.LogWarning(AttendanceDeviceLogMessages.KeyRejected, prefix);
            return Refuse(null, AttendanceDeviceMessages.KeyInvalid);
        }

        if (!device.IsActive) return Refuse(device, AttendanceDeviceMessages.DeviceOff);

        var tenant = await _tenants.GetByIdAsync(device.TenantId, cancellationToken);
        var company = tenant?.Companies.FirstOrDefault(c => c.Id == device.CompanyId && c.IsActive);
        if (tenant == null || company == null || !tenant.AllowsSignIn || tenant.IsReadOnly(DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime))
            || !tenant.HasModule(ModuleCodes.Attendance))
        {
            return Refuse(device, AttendanceDeviceMessages.OrganizationUnavailable);
        }

        _scope.SetTenant(new TenantContextSnapshot(tenant.Id, tenant.Uuid, tenant.Status, company.Id, company.Uuid, new[] { company.Id }));
        return (device, company.Name, null);
    }

    private (AttendanceDevice?, string?, string?) Refuse(AttendanceDevice? device, string reason)
    {
        if (device != null) _logger.LogWarning(AttendanceDeviceLogMessages.DeviceRefused, device.Id, reason);
        return (null, null, reason);
    }
}
