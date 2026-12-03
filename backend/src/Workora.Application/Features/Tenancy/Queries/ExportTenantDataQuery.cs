using Microsoft.Extensions.Logging;
using MediatR;
using Workora.Application.Features.Tenancy.Common;

namespace Workora.Application.Features.Tenancy.Queries;

/// <summary>
/// Exports an organization's data (platform).
/// </summary>
/// <param name="TenantUuid">The tenant uuid.</param>
public sealed record ExportTenantDataQuery(Guid TenantUuid) : IRequest<TenantExportFile>;
