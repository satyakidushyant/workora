using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Announcements.DTOs;
using Workora.Application.Features.Announcements.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Announcements.Handlers;

/// <summary>The active company's announcements: all of them for HR, and the current ones for whoever is signed in.</summary>
public class AnnouncementQueryHandlers :
    IRequestHandler<GetAnnouncementsQuery, ApiResponse<PagedResponse<AnnouncementDto>>>,
    IRequestHandler<GetCurrentAnnouncementsQuery, ApiResponse<List<AnnouncementDto>>>
{
    private readonly IAnnouncementRepository _announcements;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="AnnouncementQueryHandlers"/> class.</summary>
    public AnnouncementQueryHandlers(IAnnouncementRepository announcements, ISelfServiceEmployeeResolver self, ITenantContext tenant,
        IDateTimeProvider clock)
    {
        _announcements = announcements;
        _self = self;
        _tenant = tenant;
        _clock = clock;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private int? ActiveCompanyId() => _tenant.ResolveCompanyId() is int id and > 0 ? id : null;

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<AnnouncementDto>>> Handle(GetAnnouncementsQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<PagedResponse<AnnouncementDto>>.Fail(AnnouncementMessages.NoCompany);
        var (items, total) = await _announcements.GetPagedAsync(companyId, request.PageNumber, request.PageSize, cancellationToken);
        var today = Today;
        return ApiResponse<PagedResponse<AnnouncementDto>>.Success(new PagedResponse<AnnouncementDto>(
            items.Select(a => AnnouncementDto.From(a, today)).ToList(), total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<List<AnnouncementDto>>> Handle(GetCurrentAnnouncementsQuery request, CancellationToken cancellationToken)
    {
        if (ActiveCompanyId() is not int companyId) return ApiResponse<List<AnnouncementDto>>.Fail(AnnouncementMessages.NoCompany);

        // Someone without an employee record of this company sees the company-wide ones only.
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        var branchId = employee != null && employee.CompanyId == companyId ? employee.BranchId : (int?)null;
        var today = Today;
        var current = await _announcements.GetCurrentAsync(companyId, today, branchId, AnnouncementLimits.MaxCurrent, cancellationToken);
        return ApiResponse<List<AnnouncementDto>>.Success(current.Select(a => AnnouncementDto.From(a, today)).ToList());
    }
}
