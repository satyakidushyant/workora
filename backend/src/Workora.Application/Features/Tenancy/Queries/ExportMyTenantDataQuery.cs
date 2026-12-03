using Microsoft.Extensions.Logging;
using MediatR;
using Workora.Application.Features.Tenancy.Common;

namespace Workora.Application.Features.Tenancy.Queries;

/// <summary>
/// Exports the current organization's data (TenantAdmin, <c>tenant.manage</c>).
/// </summary>
public sealed record ExportMyTenantDataQuery : IRequest<TenantExportFile>;
