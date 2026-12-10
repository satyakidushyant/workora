using MediatR;
using Workora.Application.Features.Support.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Support.Commands;

/// <summary>
/// Makes a one-time code that opens <paramref name="TenantUuid"/> in the organization portal in support mode (FR-AC.5).
/// </summary>
/// <param name="TenantUuid">The organization to open.</param>
/// <param name="Reason">Why; sent with every request of the session and written to the organization's support log.</param>
/// <param name="AllowChanges">Whether the session may make changes; needs <c>superadmin.tenant.write</c>.</param>
public sealed record CreateSupportHandoffCommand(Guid TenantUuid, string Reason, bool AllowChanges) : IRequest<ApiResponse<SupportHandoffDto>>;

/// <summary>Uses a hand-over code once and starts the support session in the portal.</summary>
/// <param name="Code">The code from the admin app.</param>
public sealed record ExchangeSupportHandoffCommand(string Code) : IRequest<ApiResponse<SupportSessionDto>>;
