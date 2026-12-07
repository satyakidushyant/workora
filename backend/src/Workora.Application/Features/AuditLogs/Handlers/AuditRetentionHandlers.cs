using System.Globalization;
using System.Security.Cryptography;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.AuditLogs.Common;
using Workora.Application.Features.AuditLogs.DTOs;
using Workora.Application.Features.AuditLogs.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AuditLogs.Handlers;

/// <summary>
/// Handler for audit log retention: the keep period (on the tenant, changed by the owner and written to the audit trail, as tenants are
/// platform rows the trail does not record), archiving now, and downloading an archive. Every request reads only the current tenant.
/// </summary>
public class AuditRetentionHandlers :
    IRequestHandler<GetAuditRetentionQuery, ApiResponse<AuditRetentionDto>>,
    IRequestHandler<UpdateAuditRetentionCommand, ApiResponse<AuditRetentionDto>>,
    IRequestHandler<RunAuditArchiveCommand, ApiResponse<AuditRetentionDto>>,
    IRequestHandler<DownloadAuditArchiveQuery, ApiResponse<AuditExportFile>>
{
    private readonly IAuditLogRepository _logs;
    private readonly IAuditArchiveRepository _archives;
    private readonly IGenericRepository<Tenant> _tenants;
    private readonly IUserRepository _users;
    private readonly IAuditArchiver _archiver;
    private readonly IFileStorageService _storage;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserService _currentUser;
    private readonly IClientInfo _client;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the handler.</summary>
    public AuditRetentionHandlers(IAuditLogRepository logs, IAuditArchiveRepository archives, IGenericRepository<Tenant> tenants, IUserRepository users,
        IAuditArchiver archiver, IFileStorageService storage, IUnitOfWork unitOfWork, ITenantContext tenant, ICurrentUserService currentUser,
        IClientInfo client, IDateTimeProvider clock)
    {
        _logs = logs;
        _archives = archives;
        _tenants = tenants;
        _users = users;
        _archiver = archiver;
        _storage = storage;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
        _currentUser = currentUser;
        _client = client;
        _clock = clock;
    }

    private async Task<AuditRetentionDto> ReadAsync(Tenant tenant, CancellationToken cancellationToken)
    {
        var oldest = await _logs.GetOldestAsync(tenant.Id, cancellationToken);
        var before = AuditRetention.ArchiveBefore(_clock.UtcNow, tenant.AuditKeepMonths);
        var due = 0;
        foreach (var month in AuditRetention.DueMonths(oldest, before))
        {
            var (entries, signIns) = await _logs.CountBetweenAsync(tenant.Id, AuditRetention.Start(month), AuditRetention.Start(month.AddMonths(1)), cancellationToken);
            if (entries + signIns > 0) due++;
        }
        var archives = (await _archives.GetAllAsync(tenant.Id, cancellationToken)).Select(AuditArchiveDto.From).ToList();
        return new AuditRetentionDto(tenant.AuditKeepMonths, Tenant.AuditKeepMonthsMin, Tenant.AuditKeepMonthsMax, before,
            oldest is { } o ? DateOnly.FromDateTime(o.ToOffset(AuditRetention.India).DateTime) : null, due, archives,
            _currentUser.HasPermission(PolicyNames.Tenant.Manage));
    }

    private async Task<Tenant?> TenantAsync(CancellationToken cancellationToken) =>
        _tenant.TenantId is { } id ? await _tenants.GetByIdAsync(id, cancellationToken) : null;

    /// <inheritdoc />
    public async Task<ApiResponse<AuditRetentionDto>> Handle(GetAuditRetentionQuery request, CancellationToken cancellationToken)
    {
        var tenant = await TenantAsync(cancellationToken);
        return tenant == null
            ? ApiResponse<AuditRetentionDto>.Fail(AuditLogMessages.NoTenant)
            : ApiResponse<AuditRetentionDto>.Success(await ReadAsync(tenant, cancellationToken), AuditLogMessages.RetentionLoaded);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditRetentionDto>> Handle(UpdateAuditRetentionCommand request, CancellationToken cancellationToken)
    {
        var tenant = await TenantAsync(cancellationToken);
        if (tenant == null) return ApiResponse<AuditRetentionDto>.Fail(AuditLogMessages.NoTenant);

        var old = tenant.AuditKeepMonths;
        if (old != request.KeepMonths)
        {
            tenant.SetAuditKeepMonths(request.KeepMonths);
            var actor = _currentUser.UserId is { } uuid ? await _users.GetByUuidAsync(uuid, cancellationToken) : null;
            var log = AuditLog.Create(AuditLimits.Updated, AuditLogMessages.RetentionRecord, tenant.Id.ToString(CultureInfo.InvariantCulture), actor?.Id,
                actor?.Email.Value, $"{{\"KeepMonths\":{old}}}", $"{{\"KeepMonths\":{request.KeepMonths}}}", _client.IpAddress, _client.UserAgent,
                null, _tenant.IsSupportMode);
            log.AssignTenant(tenant.Id);
            await _logs.AddAsync(log, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return ApiResponse<AuditRetentionDto>.Success(await ReadAsync(tenant, cancellationToken),
            string.Format(AuditLogMessages.RetentionSavedFormat, request.KeepMonths));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditRetentionDto>> Handle(RunAuditArchiveCommand request, CancellationToken cancellationToken)
    {
        var tenant = await TenantAsync(cancellationToken);
        if (tenant == null) return ApiResponse<AuditRetentionDto>.Fail(AuditLogMessages.NoTenant);
        var run = await _archiver.ArchiveDueAsync(cancellationToken);
        var message = run.Months.Count == 0
            ? AuditLogMessages.NothingToArchive
            : string.Format(AuditLogMessages.ArchivedFormat, run.Months.Count == 1 ? "1 month" : $"{run.Months.Count} months", string.Join(", ", run.Months));
        return ApiResponse<AuditRetentionDto>.Success(await ReadAsync(tenant, cancellationToken), message);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<AuditExportFile>> Handle(DownloadAuditArchiveQuery request, CancellationToken cancellationToken)
    {
        if (_tenant.TenantId is not { } tenantId) return ApiResponse<AuditExportFile>.Fail(AuditLogMessages.NoTenant);
        var archive = await _archives.GetAsync(tenantId, request.Id, cancellationToken);
        if (archive == null) return ApiResponse<AuditExportFile>.Fail(AuditLogMessages.ArchiveNotFound);

        await using var stored = await _storage.OpenReadAsync(archive.FilePath, cancellationToken);
        if (stored == null) return ApiResponse<AuditExportFile>.Fail(AuditLogMessages.ArchiveFileMissing);
        var copy = new MemoryStream();
        await stored.CopyToAsync(copy, cancellationToken);
        copy.Position = 0;
        var sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(copy, cancellationToken));
        if (!string.Equals(sha256, archive.Sha256, StringComparison.Ordinal))
        {
            await copy.DisposeAsync();
            return ApiResponse<AuditExportFile>.Fail(AuditLogMessages.ArchiveChanged);
        }
        copy.Position = 0;
        return ApiResponse<AuditExportFile>.Success(
            new AuditExportFile(copy, $"audit-{AuditRetention.MonthKey(archive.PeriodYear, archive.PeriodMonth)}.zip", "application/zip"));
    }
}
