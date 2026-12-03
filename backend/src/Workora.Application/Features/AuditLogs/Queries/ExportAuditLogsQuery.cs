using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.AuditLogs.Queries;

/// <summary>
/// Query to export audit logs as CSV metadata.
/// </summary>
public record ExportAuditLogsQuery(int CompanyId) : IRequest<ApiResponse<string>>;
