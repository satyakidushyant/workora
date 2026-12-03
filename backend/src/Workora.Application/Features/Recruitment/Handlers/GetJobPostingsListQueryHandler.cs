using AutoMapper;
using MediatR;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Domain.Interfaces;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Handlers;

/// <summary>
/// Handler for <see cref="GetJobPostingsListQuery"/>.
/// </summary>
public class GetJobPostingsListQueryHandler : IRequestHandler<GetJobPostingsListQuery, ApiResponse<PagedResponse<JobPostingDto>>>
{
    private readonly IRecruitmentRepository _recruitmentRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetJobPostingsListQueryHandler"/> class.
    /// </summary>
    public GetJobPostingsListQueryHandler(
        IRecruitmentRepository recruitmentRepository,
        ITenantContext tenantContext,
        IMapper mapper)
    {
        _recruitmentRepository = recruitmentRepository;
        _tenantContext = tenantContext;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<PagedResponse<JobPostingDto>>> Handle(GetJobPostingsListQuery request, CancellationToken cancellationToken)
    {
        var targetCompanyId = _tenantContext.ResolveCompanyId(request.CompanyId);

        var jobs = await _recruitmentRepository.GetJobsPagedAsync(
            request.PageNumber,
            request.PageSize,
            targetCompanyId,
            request.DepartmentId,
            request.Status,
            request.SearchTerm,
            cancellationToken);

        var totalCount = await _recruitmentRepository.GetJobsCountAsync(
            targetCompanyId,
            request.DepartmentId,
            request.Status,
            request.SearchTerm,
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<JobPostingDto>>(jobs);
        var paged = new PagedResponse<JobPostingDto>(dtos, totalCount, request.PageNumber, request.PageSize);

        return ApiResponse<PagedResponse<JobPostingDto>>.Success(paged);
    }
}
