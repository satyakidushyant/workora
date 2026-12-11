using AutoMapper;
using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Attendance.Common;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Application.Features.Attendance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Handlers;

/// <summary>
/// Handler for <see cref="GetAttendanceCorrectionsListQuery"/>.
/// </summary>
public class GetAttendanceCorrectionsListQueryHandler : IRequestHandler<GetAttendanceCorrectionsListQuery, ApiResponse<PagedResponse<AttendanceCorrectionDto>>>
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;
    private readonly ICorrectionReviewerResolver _reviewers;
    private readonly IEntityIdResolver _ids;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetAttendanceCorrectionsListQueryHandler"/> class.
    /// </summary>
    public GetAttendanceCorrectionsListQueryHandler(
        IAttendanceRepository attendanceRepository,
        ITenantContext tenantContext,
        IMapper mapper,
        ICorrectionReviewerResolver reviewers,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _attendanceRepository = attendanceRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
        _reviewers = reviewers;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<AttendanceCorrectionDto>>> Handle(GetAttendanceCorrectionsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = await _tenantContext.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken);

        var reviewer = await _reviewers.ResolveAsync(cancellationToken);
        var queue = request.AwaitingMe ? reviewer.Queue() : null;

        var corrections = await _attendanceRepository.GetCorrectionsPagedAsync(
            request.PageNumber,
            request.PageSize,
            request.Status,
            targetCompanyId,
            queue: queue,
            cancellationToken: cancellationToken);

        var totalCount = await _attendanceRepository.GetCorrectionsCountAsync(
            request.Status,
            targetCompanyId,
            queue: queue,
            cancellationToken: cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<AttendanceCorrectionDto>>(corrections);
        for (var i = 0; i < dtos.Count; i++)
        {
            dtos[i].CanDecide = reviewer.CanDecide(corrections[i]);
        }

        var paged = new PagedResponse<AttendanceCorrectionDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<AttendanceCorrectionDto>>.Success(paged);
    }
}
