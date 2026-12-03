using Microsoft.Extensions.Logging;
using MediatR;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Commands;

/// <summary>
/// Purges a cancelled organization's data now instead of waiting for the 90-day purge (platform).
/// </summary>
/// <param name="TenantUuid">The tenant uuid.</param>
/// <param name="ConfirmCode">Must equal the organization code, to prevent purging the wrong tenant.</param>
public sealed record PurgeTenantDataCommand(Guid TenantUuid, string ConfirmCode) : IRequest<ApiResponse<IReadOnlyDictionary<string, int>>>;
