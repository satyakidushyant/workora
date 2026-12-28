using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Training.Commands;
using Workora.Application.Features.Training.Common;
using Workora.Application.Features.Training.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Handlers;

/// <summary>Handler for nominations, sign-ups, withdrawals, outcomes and feedback.</summary>
public class TrainingEnrollmentCommandHandlers :
    IRequestHandler<NominateForTrainingCommand, ApiResponse<TrainingProgramDetailDto>>,
    IRequestHandler<EnrolInTrainingCommand, ApiResponse<TrainingProgramDetailDto>>,
    IRequestHandler<WithdrawFromTrainingCommand, ApiResponse<TrainingProgramDetailDto>>,
    IRequestHandler<RecordTrainingOutcomeCommand, ApiResponse<TrainingProgramDetailDto>>,
    IRequestHandler<GiveTrainingFeedbackCommand, ApiResponse<TrainingProgramDetailDto>>
{
    private readonly ITrainingRepository _training;
    private readonly ITrainingActorResolver _actors;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TrainingEnrollmentCommandHandlers(ITrainingRepository training, ITrainingActorResolver actors, IDateTimeProvider clock, IUnitOfWork unitOfWork, IEntityIdResolver ids)
    {
        _ids = ids;
        _training = training;
        _actors = actors;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<TrainingProgramDetailDto> NotAllowed() => ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.ActionNotAllowed);

    private static ApiResponse<TrainingProgramDetailDto> FieldFail(string field, string message) =>
        ApiResponse<TrainingProgramDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<ApiResponse<TrainingProgramDetailDto>> SavedAsync(TrainingProgram program, TrainingActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _training.GetDetailAsync(program.Id, cancellationToken);
        return ApiResponse<TrainingProgramDetailDto>.Success(TrainingProgramDetailDto.From(saved!, actor, Today), message);
    }

    private async Task<(TrainingProgram? Program, TrainingEnrollment? Enrollment, TrainingActor Actor)> LoadEnrollmentAsync(Guid enrollmentId, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var programId = await _training.GetProgramIdOfEnrollmentAsync(await _ids.IdOrNoMatchAsync<TrainingEnrollment>(enrollmentId, cancellationToken), cancellationToken);
        var program = programId.HasValue ? await _training.GetDetailAsync(programId.Value, cancellationToken) : null;
        var enrollment = program?.Enrollments.FirstOrDefault(e => e.Uuid == enrollmentId);
        if (program == null || enrollment == null || !actor.SeesEnrollment(enrollment)) return (null, null, actor);
        return (program, enrollment, actor);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(NominateForTrainingCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var program = await _training.GetDetailAsync(await _ids.IdOrNoMatchAsync<TrainingProgram>(request.ProgramId, cancellationToken), cancellationToken);
        if (program == null || !actor.CanSee(program)) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.ProgramNotFound);
        if (!actor.Actions(program, Today).Nominate) return NotAllowed();

        var employeeIds = await _ids.IdsOrNoMatchAsync<Employee>(request.EmployeeIds, cancellationToken);
        if (!actor.CanManage)
        {
            // Managers nominate only their own reports, one by one.
            if (request.DepartmentId.HasValue || employeeIds.Any(id => !actor.ReportIds.Contains(id)))
                return FieldFail("employeeIds", TrainingMessages.OnlyYourReports);
        }

        var eligible = await _training.GetEligibleEmployeeIdsAsync(program.CompanyId, employeeIds,
            await _ids.FilterIdAsync<Department>(request.DepartmentId, cancellationToken), cancellationToken);
        if (employeeIds.Except(eligible).Any())
            return FieldFail("employeeIds", TrainingMessages.ChooseEmployeesOfThisCompany);
        if (eligible.All(id => program.LiveEnrollmentOf(id) != null))
            return FieldFail("employeeIds", TrainingMessages.NobodyToNominate);

        IReadOnlyList<TrainingEnrollment> made;
        try
        {
            made = program.Enrol(eligible, actor.Name, _clock.UtcNow);
        }
        catch (DomainException e)
        {
            return FieldFail("employeeIds", e.Message);
        }
        return await SavedAsync(program, actor, made.Count == 1 ? TrainingMessages.NominatedOne : string.Format(TrainingMessages.NominatedManyFormat, made.Count), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(EnrolInTrainingCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        if (!actor.EmployeeId.HasValue) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.NotLinked);
        var program = await _training.GetDetailAsync(await _ids.IdOrNoMatchAsync<TrainingProgram>(request.ProgramId, cancellationToken), cancellationToken);
        if (program == null || !actor.CanSee(program)) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.ProgramNotFound);

        var today = Today;
        if (program.LiveEnrollmentOf(actor.EmployeeId.Value) != null) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.AlreadyEnrolled);
        if (!program.AllowSelfEnrol) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.SelfEnrolNotAllowed);
        if (!program.TakesSignUps(today)) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.SignUpClosed);
        if (program.SeatsLeft == 0) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.ProgramIsFull);

        try
        {
            program.Enrol(new[] { actor.EmployeeId.Value }, null, _clock.UtcNow);
        }
        catch (DomainException e)
        {
            return ApiResponse<TrainingProgramDetailDto>.Fail(e.Message);
        }
        return await SavedAsync(program, actor, TrainingMessages.Enrolled, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(WithdrawFromTrainingCommand request, CancellationToken cancellationToken)
    {
        var (program, enrollment, actor) = await LoadEnrollmentAsync(request.EnrollmentId, cancellationToken);
        if (program == null || enrollment == null) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.EnrollmentNotFound);
        if (!actor.Actions(program, enrollment, Today).Withdraw) return NotAllowed();

        enrollment.Withdraw();
        return await SavedAsync(program, actor, TrainingMessages.Withdrawn, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(RecordTrainingOutcomeCommand request, CancellationToken cancellationToken)
    {
        var (program, enrollment, actor) = await LoadEnrollmentAsync(request.EnrollmentId, cancellationToken);
        if (program == null || enrollment == null) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.EnrollmentNotFound);
        if (!actor.Actions(program, enrollment, Today).RecordOutcome) return NotAllowed();

        enrollment.RecordOutcome(request.Completed, request.Score, _clock.UtcNow);
        return await SavedAsync(program, actor, TrainingMessages.OutcomeRecorded, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(GiveTrainingFeedbackCommand request, CancellationToken cancellationToken)
    {
        var (program, enrollment, actor) = await LoadEnrollmentAsync(request.EnrollmentId, cancellationToken);
        if (program == null || enrollment == null) return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.EnrollmentNotFound);
        if (!actor.Actions(program, enrollment, Today).GiveFeedback) return NotAllowed();

        enrollment.GiveFeedback(request.Rating, request.Comment, _clock.UtcNow);
        return await SavedAsync(program, actor, TrainingMessages.FeedbackSaved, cancellationToken);
    }
}
