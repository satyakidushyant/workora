using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Recruitment.Common;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Recruitment.Handlers;

/// <summary>Handler for the recruitment queries of signed-in users.</summary>
public class RecruitmentQueryHandlers :
    IRequestHandler<GetJobPostingsQuery, ApiResponse<JobPageDto>>,
    IRequestHandler<GetJobPostingQuery, ApiResponse<JobDetailDto>>,
    IRequestHandler<GetCandidatesQuery, ApiResponse<CandidatePageDto>>,
    IRequestHandler<GetCandidateQuery, ApiResponse<CandidateDetailDto>>,
    IRequestHandler<GetOffersQuery, ApiResponse<OfferPageDto>>,
    IRequestHandler<GetMyInterviewsQuery, ApiResponse<IReadOnlyList<MyInterviewDto>>>
{
    private readonly IRecruitmentRepository _recruitment;
    private readonly IRecruitmentActorResolver _actors;
    private readonly IDateTimeProvider _clock;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public RecruitmentQueryHandlers(IRecruitmentRepository recruitment, IRecruitmentActorResolver actors, IDateTimeProvider clock, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _recruitment = recruitment;
        _actors = actors;
        _clock = clock;
        _tenant = tenant;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<JobPageDto>> Handle(GetJobPostingsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = actor.SeesPipeline ? await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1 : -1;
        var (items, total) = await _recruitment.GetJobsPagedAsync(companyId, request.Status, await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken), request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        var counts = await _recruitment.GetStageCountsAsync(items.Select(j => j.Id).ToList(), cancellationToken);
        var (open, active, interviews, offers) = await _recruitment.CountAsync(companyId, _clock.UtcNow, cancellationToken);
        return ApiResponse<JobPageDto>.Success(new JobPageDto(
            items.Select(j => JobDto.From(j, StageCountsDto.From(counts.GetValueOrDefault(j.Id)), actor)).ToList(),
            total, request.PageNumber, request.PageSize, new RecruitmentCountsDto(open, active, interviews, offers)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<JobDetailDto>> Handle(GetJobPostingQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var job = actor.SeesPipeline ? await _recruitment.GetJobAsync(await _ids.IdOrNoMatchAsync<JobPosting>(request.Id, cancellationToken), cancellationToken) : null;
        if (job == null) return ApiResponse<JobDetailDto>.Fail(RecruitmentMessages.JobPostingNotFound);
        var counts = await _recruitment.GetStageCountsAsync(new[] { job.Id }, cancellationToken);
        var candidates = await _recruitment.GetCandidatesForJobAsync(job.Id, cancellationToken);
        var now = _clock.UtcNow;
        return ApiResponse<JobDetailDto>.Success(new JobDetailDto(
            JobDto.From(job, StageCountsDto.From(counts.GetValueOrDefault(job.Id)), actor),
            await _ids.CandidateDtosAsync(candidates, actor, now, cancellationToken)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidatePageDto>> Handle(GetCandidatesQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = actor.SeesPipeline ? await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1 : -1;
        var (items, total) = await _recruitment.GetCandidatesPagedAsync(companyId, await _ids.FilterIdAsync<JobPosting>(request.JobPostingId, cancellationToken), request.Stage, request.ActiveOnly,
            request.SearchTerm, request.PageNumber, request.PageSize, cancellationToken);
        var now = _clock.UtcNow;
        return ApiResponse<CandidatePageDto>.Success(new CandidatePageDto(
            await _ids.CandidateDtosAsync(items, actor, now, cancellationToken), total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CandidateDetailDto>> Handle(GetCandidateQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var candidate = await _recruitment.GetCandidateDetailAsync(await _ids.IdOrNoMatchAsync<Candidate>(request.Id, cancellationToken), cancellationToken);
        return candidate == null || !actor.CanSee(candidate)
            ? ApiResponse<CandidateDetailDto>.Fail(RecruitmentMessages.CandidateNotFound)
            : ApiResponse<CandidateDetailDto>.Success(CandidateDetailDto.From(candidate, await _ids.FindUuidAsync<Employee>(candidate.EmployeeId, cancellationToken), actor, _clock.UtcNow));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OfferPageDto>> Handle(GetOffersQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = actor.SeesOffers ? await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1 : -1;
        var now = _clock.UtcNow;
        var (items, total) = await _recruitment.GetOffersPagedAsync(companyId, request.Status, now, request.SearchTerm,
            request.PageNumber, request.PageSize, cancellationToken);
        return ApiResponse<OfferPageDto>.Success(new OfferPageDto(
            items.Select(o => OfferDto.From(o, o.Candidate, actor, now)).ToList(), total, request.PageNumber, request.PageSize));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<MyInterviewDto>>> Handle(GetMyInterviewsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (actor.EmployeeId is not int employeeId) return ApiResponse<IReadOnlyList<MyInterviewDto>>.Success(new List<MyInterviewDto>());
        var items = await _recruitment.GetInterviewsForInterviewerAsync(employeeId, cancellationToken);
        return ApiResponse<IReadOnlyList<MyInterviewDto>>.Success(items.Select(i => MyInterviewDto.From(i, actor)).ToList());
    }
}
