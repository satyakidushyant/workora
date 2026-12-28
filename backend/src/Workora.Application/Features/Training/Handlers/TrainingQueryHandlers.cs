using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Training.Common;
using Workora.Application.Features.Training.DTOs;
using Workora.Application.Features.Training.Queries;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Handlers;

/// <summary>Handler for reading training programs and training histories.</summary>
public class TrainingQueryHandlers :
    IRequestHandler<GetTrainingProgramsQuery, ApiResponse<TrainingProgramPageDto>>,
    IRequestHandler<GetTrainingProgramQuery, ApiResponse<TrainingProgramDetailDto>>,
    IRequestHandler<GetMyTrainingQuery, ApiResponse<MyTrainingDto>>,
    IRequestHandler<GetEmployeeTrainingQuery, ApiResponse<IReadOnlyList<TrainingRecordDto>>>,
    IRequestHandler<GetTrainingNomineesQuery, ApiResponse<IReadOnlyList<TrainingNomineeDto>>>
{
    private readonly ITrainingRepository _training;
    private readonly IEmployeeRepository _employees;
    private readonly ITrainingActorResolver _actors;
    private readonly IDateTimeProvider _clock;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TrainingQueryHandlers(ITrainingRepository training, IEmployeeRepository employees, ITrainingActorResolver actors,
        IDateTimeProvider clock, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _training = training;
        _employees = employees;
        _actors = actors;
        _clock = clock;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    /// <summary>The employee's records the actor may see; drafts only for HR.</summary>
    private async Task<IReadOnlyList<TrainingRecordDto>> RecordsAsync(int employeeId, TrainingActor actor, DateOnly today, CancellationToken cancellationToken)
    {
        var programs = await _training.GetForEmployeeAsync(employeeId, cancellationToken);
        return programs
            .Where(p => actor.SeesAll || p.Status != TrainingProgramStatus.Draft)
            .Select(p => (Program: p, Enrollment: p.Enrollments.First(e => e.EmployeeId == employeeId)))
            .Where(x => x.Enrollment.Status != TrainingEnrollmentStatus.Withdrawn)
            .Select(x => new TrainingRecordDto(TrainingProgramDto.From(x.Program),
                TrainingEnrollmentDto.From(x.Enrollment, actor, actor.Actions(x.Program, x.Enrollment, today))))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramPageDto>> Handle(GetTrainingProgramsQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!(actor.CanView || actor.CanManage) || companyId == null) return ApiResponse<TrainingProgramPageDto>.Fail(TrainingMessages.ActionNotAllowed);

        var today = Today;
        var (items, total) = await _training.GetPagedAsync(companyId.Value, actor.SeesAll, request.Status, request.Category, request.UpcomingOnly, request.SearchTerm,
            today, request.PageNumber, request.PageSize, cancellationToken);
        var (upcoming, running, drafts, completed) = await _training.CountAsync(companyId.Value, today, new DateOnly(today.Year, 1, 1), cancellationToken);
        return ApiResponse<TrainingProgramPageDto>.Success(new TrainingProgramPageDto(
            items.Select(TrainingProgramDto.From).ToList(), total, request.PageNumber, request.PageSize,
            new TrainingCountsDto(upcoming, running, actor.SeesAll ? drafts : 0, completed)));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(GetTrainingProgramQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var program = await _training.GetDetailAsync(await _ids.IdOrNoMatchAsync<TrainingProgram>(request.Id, cancellationToken), cancellationToken);
        if (program == null || !actor.CanSee(program)) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.ProgramNotFound);
        return ApiResponse<TrainingProgramDetailDto>.Success(TrainingProgramDetailDto.From(program, actor, Today));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<MyTrainingDto>> Handle(GetMyTrainingQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.EmployeeId.HasValue || companyId == null) return ApiResponse<MyTrainingDto>.Fail(TrainingMessages.NotLinked);

        var today = Today;
        var me = actor.EmployeeId.Value;
        var records = await RecordsAsync(me, actor, today, cancellationToken);
        var signUps = await _training.GetSignUpsAsync(companyId.Value, today, cancellationToken);
        return ApiResponse<MyTrainingDto>.Success(new MyTrainingDto(records,
            signUps.Where(p => p.LiveEnrollmentOf(me) == null).Select(TrainingProgramDto.From).ToList()));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<TrainingRecordDto>>> Handle(GetEmployeeTrainingQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var employee = await _employees.GetByUuidAsync(request.EmployeeId, cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        var allowed = employee != null && employee.CompanyId == companyId
            && (actor.SeesAll || actor.ReportIds.Contains(employee.Id) || actor.EmployeeId == employee.Id);
        if (!allowed) return ApiResponse<IReadOnlyList<TrainingRecordDto>>.Fail(TrainingMessages.ActionNotAllowed);

        return ApiResponse<IReadOnlyList<TrainingRecordDto>>.Success(await RecordsAsync(employee!.Id, actor, Today, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<TrainingNomineeDto>>> Handle(GetTrainingNomineesQuery request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var program = await _training.GetDetailAsync(await _ids.IdOrNoMatchAsync<TrainingProgram>(request.ProgramId, cancellationToken), cancellationToken);
        if (program == null || !actor.CanSee(program)) return ApiResponse<IReadOnlyList<TrainingNomineeDto>>.Fail(TrainingMessages.ProgramNotFound);
        if (!actor.Actions(program, Today).Nominate) return ApiResponse<IReadOnlyList<TrainingNomineeDto>>.Fail(TrainingMessages.ActionNotAllowed);

        // HR may nominate anyone; a manager only their own reports.
        var employees = await _training.GetNomineesAsync(program.CompanyId, actor.CanManage ? null : actor.ReportIds, request.SearchTerm,
            TrainingLimits.NomineesShown, cancellationToken);
        return ApiResponse<IReadOnlyList<TrainingNomineeDto>>.Success(employees
            .Select(e => new TrainingNomineeDto(e.Uuid, $"{e.FirstName} {e.LastName}".Trim(), e.EmployeeCode, e.Department?.Name,
                program.LiveEnrollmentOf(e.Id) != null))
            .ToList());
    }
}
