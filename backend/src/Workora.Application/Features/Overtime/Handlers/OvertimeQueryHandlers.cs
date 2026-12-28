using MediatR;
using Workora.Application.Common;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Overtime.Common;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Application.Features.Overtime.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Handlers;

/// <summary>Handler for the overtime queries.</summary>
public class OvertimeQueryHandlers :
    IRequestHandler<GetOvertimeListQuery, ApiResponse<OvertimePageDto>>,
    IRequestHandler<GetMyOvertimeQuery, ApiResponse<IReadOnlyList<OvertimeRequestDto>>>
{
    private readonly IOvertimeRequestRepository _requests;
    private readonly IOvertimeReviewerResolver _reviewers;
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public OvertimeQueryHandlers(IOvertimeRequestRepository requests, IOvertimeReviewerResolver reviewers, ISelfServiceEmployeeResolver self, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _requests = requests;
        _reviewers = reviewers;
        _self = self;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OvertimePageDto>> Handle(GetOvertimeListQuery request, CancellationToken cancellationToken)
    {
        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        if (!reviewer.IsHr && reviewer.EmployeeId == null)
        {
            return ApiResponse<OvertimePageDto>.Success(new OvertimePageDto(new List<OvertimeRequestDto>(), 0, request.PageNumber, request.PageSize, 0));
        }

        var companyId = await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1;
        var (items, total, hours) = await _requests.GetPagedAsync(companyId, request.Status, request.FromDate, request.ToDate,
            reviewer.IsHr ? null : reviewer.EmployeeId, request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<OvertimePageDto>.Success(new OvertimePageDto(
            await OvertimeRequestDto.FromAsync(items, reviewer, _ids, cancellationToken), total, request.PageNumber, request.PageSize, hours));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<OvertimeRequestDto>>> Handle(GetMyOvertimeQuery request, CancellationToken cancellationToken)
    {
        var (employee, error) = await _self.ResolveAsync(cancellationToken);
        if (employee == null)
        {
            return ApiResponse<IReadOnlyList<OvertimeRequestDto>>.Fail(error!);
        }

        var items = await _requests.GetByEmployeeIdAsync(employee.Id, cancellationToken);
        return ApiResponse<IReadOnlyList<OvertimeRequestDto>>.Success(await OvertimeRequestDto.FromAsync(items, null, _ids, cancellationToken, own: true));
    }
}
