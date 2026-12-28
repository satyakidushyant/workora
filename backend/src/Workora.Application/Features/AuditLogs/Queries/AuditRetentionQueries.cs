using MediatR;
using Workora.Application.Features.AuditLogs.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AuditLogs.Queries;

/// <summary>The organization's audit log keep period and archives.</summary>
public sealed record GetAuditRetentionQuery : IRequest<ApiResponse<AuditRetentionDto>>;

/// <summary>One archived month as its zip file, checked against its SHA-256 first.</summary>
public sealed record DownloadAuditArchiveQuery(Guid Id) : IRequest<ApiResponse<AuditExportFile>>;

/// <summary>Changes how many months the live audit log keeps (the organization owner).</summary>
public sealed record UpdateAuditRetentionCommand(int KeepMonths) : IRequest<ApiResponse<AuditRetentionDto>>;

/// <summary>Archives the due months now instead of waiting for the daily run (the organization owner).</summary>
public sealed record RunAuditArchiveCommand : IRequest<ApiResponse<AuditRetentionDto>>;
