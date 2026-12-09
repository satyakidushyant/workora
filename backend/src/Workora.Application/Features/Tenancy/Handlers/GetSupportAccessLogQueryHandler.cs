using MediatR;
using Workora.Application.Common.Exceptions;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Tenancy.DTOs;
using Workora.Application.Features.Tenancy.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Errors;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Tenancy.Handlers;

/// <summary>
/// Handler for <see cref="GetSupportAccessLogQuery"/>.
/// </summary>
public class GetSupportAccessLogQueryHandler : IRequestHandler<GetSupportAccessLogQuery, ApiResponse<PagedResponse<SupportAccessLogDto>>>
{
    /// <summary>The audit actions written by support mode.</summary>
    public static readonly IReadOnlyCollection<string> SupportActions = new[] { "SupportAccess", "SupportWrite" };

    private readonly ITenantContext _tenantContext;
    private readonly IAuditLogRepository _auditLogs;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetSupportAccessLogQueryHandler"/> class.
    /// </summary>
    public GetSupportAccessLogQueryHandler(ITenantContext tenantContext, IAuditLogRepository auditLogs)
    {
        _tenantContext = tenantContext;
        _auditLogs = auditLogs;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<SupportAccessLogDto>>> Handle(GetSupportAccessLogQuery request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId
                       ?? throw new TenantAccessException(400, TenancyErrorCodes.TenantContextMissing, TenancyMessages.NoOrganizationIsSelected);

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var (items, total) = await _auditLogs.GetByActionsPagedAsync(tenantId, SupportActions, pageNumber, pageSize, cancellationToken);

        var rows = items
            .Select(a => new SupportAccessLogDto(a.Action, a.ActorEmail, a.NewValues, a.IpAddress, a.Timestamp, a.Uuid))
            .ToList();

        return ApiResponse<PagedResponse<SupportAccessLogDto>>.Success(new PagedResponse<SupportAccessLogDto>(rows, total, pageNumber, pageSize));
    }
}
