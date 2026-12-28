using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Performance.Commands;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Performance.DTOs;
using Workora.Application.Features.Performance.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Handlers;

/// <summary>Review cycles (HR).</summary>
public class CycleHandlers :
    IRequestHandler<GetCyclesQuery, ApiResponse<IReadOnlyList<CycleDto>>>,
    IRequestHandler<GetCycleQuery, ApiResponse<CycleDetailDto>>,
    IRequestHandler<CreateCycleCommand, ApiResponse<CycleDetailDto>>,
    IRequestHandler<UpdateCycleCommand, ApiResponse<CycleDetailDto>>,
    IRequestHandler<AddParticipantsCommand, ApiResponse<CycleDetailDto>>,
    IRequestHandler<CloseCycleCommand, ApiResponse<CycleDetailDto>>
{
    private readonly IPerformanceRepository _repo;
    private readonly IEmployeeRepository _employees;
    private readonly IPerformanceActorResolver _actors;
    private readonly ITenantContext _tenant;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public CycleHandlers(IPerformanceRepository repo, IEmployeeRepository employees, IPerformanceActorResolver actors,
        ITenantContext tenant, IDateTimeProvider clock, IUnitOfWork unitOfWork,
        IEntityIdResolver ids)
    {
        _ids = ids;
        _repo = repo;
        _employees = employees;
        _actors = actors;
        _tenant = tenant;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private int CompanyId(int? requested = null) => _tenant.ResolveCompanyId(requested) ?? -1;

    private static ApiResponse<CycleDetailDto> NotFound() => ApiResponse<CycleDetailDto>.Fail(PerformanceMessages.CycleNotFound);

    private static ApiResponse<CycleDetailDto> FieldFail(string field, string message) =>
        ApiResponse<CycleDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<PerformanceCycle?> CycleAsync(Guid id, CancellationToken cancellationToken)
    {
        var cycle = await _repo.GetCycleAsync(await _ids.IdOrNoMatchAsync<PerformanceCycle>(id, cancellationToken), cancellationToken);
        return cycle != null && cycle.CompanyId == CompanyId() ? cycle : null;
    }

    private async Task<CycleDetailDto> DetailAsync(PerformanceCycle cycle, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var appraisals = await _repo.GetCycleAppraisalsAsync(cycle.Id, cancellationToken);
        return new CycleDetailDto(CycleDto.From(cycle, await _repo.CountCycleAsync(cycle.Id, cancellationToken)),
            appraisals.Select(a => AppraisalDto.From(a, actor)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<CycleDto>>> Handle(GetCyclesQuery request, CancellationToken cancellationToken)
    {
        var cycles = await _repo.GetCyclesAsync(await _tenant.ResolveCompanyIdAsync(_ids, request.CompanyId, cancellationToken) ?? -1, cancellationToken);
        return ApiResponse<IReadOnlyList<CycleDto>>.Success(cycles.Select(c => CycleDto.From(c.Cycle, c.Counts)).ToList());
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(GetCycleQuery request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        return cycle == null ? NotFound() : ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(CreateCycleCommand request, CancellationToken cancellationToken)
    {
        var companyId = CompanyId();
        if (await _repo.CycleNameExistsAsync(companyId, request.Name, null, cancellationToken))
            return FieldFail("name", PerformanceMessages.AnotherCycleAlreadyHasThisName);
        var cycle = PerformanceCycle.Create(companyId, request.Name, request.PeriodStart, request.PeriodEnd, request.DueDate);
        await _repo.AddCycleAsync(cycle, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken), PerformanceMessages.CycleCreated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(UpdateCycleCommand request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        if (cycle == null) return NotFound();
        if (!cycle.IsOpen) return ApiResponse<CycleDetailDto>.Fail(PerformanceMessages.CycleIsClosed);
        if (await _repo.CycleNameExistsAsync(cycle.CompanyId, request.Name, cycle.Id, cancellationToken))
            return FieldFail("name", PerformanceMessages.AnotherCycleAlreadyHasThisName);
        cycle.Edit(request.Name, request.PeriodStart, request.PeriodEnd, request.DueDate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken), PerformanceMessages.CycleUpdated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(AddParticipantsCommand request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        if (cycle == null) return NotFound();
        if (!cycle.IsOpen) return ApiResponse<CycleDetailDto>.Fail(PerformanceMessages.CycleIsClosed);

        var already = await _repo.GetCycleEmployeeIdsAsync(cycle.Id, cancellationToken);
        var eligible = await _repo.GetEligibleEmployeesAsync(cycle.CompanyId, cycle.PeriodEnd, cancellationToken);
        List<Employee> chosen;
        if (request.Everyone)
        {
            chosen = eligible.Where(e => !already.Contains(e.Id)).ToList();
        }
        else
        {
            var byUuid = eligible.ToDictionary(e => e.Uuid);
            var unknown = request.EmployeeIds.Distinct().Where(id => !byUuid.ContainsKey(id)).ToList();
            if (unknown.Count > 0)
                return FieldFail("employeeIds", PerformanceMessages.ChooseCurrentEmployeesOfThisCompany);
            chosen = request.EmployeeIds.Distinct().Select(id => byUuid[id]).Where(e => !already.Contains(e.Id)).ToList();
        }
        if (chosen.Count == 0)
            return ApiResponse<CycleDetailDto>.Fail(request.Everyone ? PerformanceMessages.EveryoneIsAlreadyInThisCycle : PerformanceMessages.TheyAreAlreadyInThisCycle);

        await _repo.AddAppraisalsAsync(chosen.Select(e => Appraisal.Create(cycle.CompanyId, cycle.Id, e.Id, e.ManagerId)), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken),
            chosen.Count == 1 ? PerformanceMessages.N1EmployeeAddedToCycle : string.Format(PerformanceMessages.EmployeesAddedToCycleFormat, chosen.Count));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CycleDetailDto>> Handle(CloseCycleCommand request, CancellationToken cancellationToken)
    {
        var cycle = await CycleAsync(request.Id, cancellationToken);
        if (cycle == null) return NotFound();
        if (!cycle.IsOpen) return ApiResponse<CycleDetailDto>.Fail(PerformanceMessages.CycleIsAlreadyClosed);
        var counts = await _repo.CountCycleAsync(cycle.Id, cancellationToken);
        var unfinished = counts.Total - counts.Finalized;
        if (counts.Total == 0) return ApiResponse<CycleDetailDto>.Fail(PerformanceMessages.AddEmployeesBeforeClosingCycle);
        if (unfinished > 0)
            return ApiResponse<CycleDetailDto>.Fail(unfinished == 1 ? PerformanceMessages.N1ReviewIsNotFinalYet : string.Format(PerformanceMessages.ReviewsAreNotFinalYetFormat, unfinished));
        cycle.Close(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ApiResponse<CycleDetailDto>.Success(await DetailAsync(cycle, cancellationToken), PerformanceMessages.CycleClosed);
    }
}
