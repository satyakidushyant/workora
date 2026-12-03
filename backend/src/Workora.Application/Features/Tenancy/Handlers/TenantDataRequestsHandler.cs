using Microsoft.Extensions.Logging;
using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Tenancy;
using Workora.Application.Features.Tenancy.Commands;
using Workora.Application.Features.Tenancy.Common;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Handlers;

/// <summary>
/// Handles tenant data export and purge (MultiTenancy_Architecture.md §9.3).
/// </summary>
public sealed class TenantDataRequestsHandler :
    IRequestHandler<ExportMyTenantDataQuery, TenantExportFile>,
    IRequestHandler<ExportTenantDataQuery, TenantExportFile>,
    IRequestHandler<PurgeTenantDataCommand, ApiResponse<IReadOnlyDictionary<string, int>>>
{
    private readonly ITenantContext _tenantContext;
    private readonly IGenericRepository<Tenant> _tenants;
    private readonly ITenantDataExporter _exporter;
    private readonly ITenantDataPurger _purger;
    private readonly ILogger<TenantDataRequestsHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantDataRequestsHandler"/> class.
    /// </summary>
    public TenantDataRequestsHandler(
        ITenantContext tenantContext,
        IGenericRepository<Tenant> tenants,
        ITenantDataExporter exporter,
        ITenantDataPurger purger,
        ILogger<TenantDataRequestsHandler> logger)
    {
        _tenantContext = tenantContext;
        _tenants = tenants;
        _exporter = exporter;
        _purger = purger;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<TenantExportFile> Handle(ExportMyTenantDataQuery request, CancellationToken cancellationToken)
    {
        if (_tenantContext.TenantId is not { } tenantId)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.TenantContextMissing, "No organization is selected.");
        }

        // The export holds bank details and document links (MT-P-03).
        if (!_tenantContext.CanViewSensitiveData)
        {
            throw new TenantAccessException(403, TenancyErrorCodes.SensitiveDataRestricted,
                "Exporting organization data in support mode requires the sensitive-data permission.");
        }

        var tenant = await _tenants.GetFirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
                     ?? throw new NotFoundException("Organization", tenantId);
        return await ExportAsync(tenant, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TenantExportFile> Handle(ExportTenantDataQuery request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        return await ExportAsync(tenant, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyDictionary<string, int>>> Handle(PurgeTenantDataCommand request, CancellationToken cancellationToken)
    {
        var tenant = await LoadAsync(request.TenantUuid, cancellationToken);
        if (tenant.Status != TenantStatus.Cancelled)
        {
            return ApiResponse<IReadOnlyDictionary<string, int>>.Fail("Only a cancelled organization can be purged. Cancel it first.");
        }

        if (tenant.DataPurgedAt.HasValue)
        {
            return ApiResponse<IReadOnlyDictionary<string, int>>.Fail("This organization's data was already purged.");
        }

        if (!string.Equals(request.ConfirmCode?.Trim(), tenant.Code, StringComparison.OrdinalIgnoreCase))
        {
            return ApiResponse<IReadOnlyDictionary<string, int>>.Fail("The confirmation code does not match the organization code.");
        }

        var counts = await _purger.PurgeAsync(tenant.Id, cancellationToken);
        return ApiResponse<IReadOnlyDictionary<string, int>>.Success(counts, $"Organization {tenant.Code} data purged.");
    }

    private async Task<TenantExportFile> ExportAsync(Tenant tenant, CancellationToken cancellationToken)
    {
        var path = Path.Combine(Path.GetTempPath(), $"workora-export-{Guid.NewGuid():N}.zip");
        try
        {
            await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var counts = await _exporter.ExportAsync(tenant.Id, file, cancellationToken);
                _logger.LogInformation("Exported tenant {TenantCode}: {Rows} rows in {Tables} tables.",
                    tenant.Code, counts.Values.Sum(), counts.Count);
            }

            return new TenantExportFile(path, $"workora-{tenant.Code.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMdd-HHmm}.zip");
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    private async Task<Tenant> LoadAsync(Guid tenantUuid, CancellationToken cancellationToken) =>
        await _tenants.GetFirstOrDefaultAsync(t => t.Uuid == tenantUuid, cancellationToken)
        ?? throw new NotFoundException("Organization", tenantUuid);
}
