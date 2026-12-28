using MediatR;
using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Training.Commands;
using Workora.Application.Features.Training.Common;
using Workora.Application.Features.Training.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Messages;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Training.Handlers;

/// <summary>Handler for creating, changing, announcing, completing and cancelling training programs.</summary>
public class TrainingProgramCommandHandlers :
    IRequestHandler<CreateTrainingProgramCommand, ApiResponse<TrainingProgramDetailDto>>,
    IRequestHandler<UpdateTrainingProgramCommand, ApiResponse<TrainingProgramDetailDto>>,
    IRequestHandler<MoveTrainingProgramCommand, ApiResponse<TrainingProgramDetailDto>>
{
    private readonly ITrainingRepository _training;
    private readonly ITrainingActorResolver _actors;
    private readonly IDateTimeProvider _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenant;
    private readonly IEntityIdResolver _ids;

    /// <summary>Initializes a new instance of the handler.</summary>
    public TrainingProgramCommandHandlers(ITrainingRepository training, ITrainingActorResolver actors, IDateTimeProvider clock,
        IUnitOfWork unitOfWork, ITenantContext tenant, IEntityIdResolver ids)
    {
        _ids = ids;
        _training = training;
        _actors = actors;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _tenant = tenant;
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

    private static ApiResponse<TrainingProgramDetailDto> NotFound() => ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.ProgramNotFound);

    private static ApiResponse<TrainingProgramDetailDto> NotAllowed() => ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.ActionNotAllowed);

    private static ApiResponse<TrainingProgramDetailDto> FieldFail(string field, string message) =>
        ApiResponse<TrainingProgramDetailDto>.Fail(message, new List<FieldError> { new(field, message) });

    private async Task<ApiResponse<TrainingProgramDetailDto>> SavedAsync(TrainingProgram program, TrainingActor actor, string message, CancellationToken cancellationToken)
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var saved = await _training.GetDetailAsync(program.Id, cancellationToken);
        return ApiResponse<TrainingProgramDetailDto>.Success(TrainingProgramDetailDto.From(saved!, actor, Today), message);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(CreateTrainingProgramCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var companyId = _tenant.ResolveCompanyId();
        if (!actor.CanManage || companyId == null) return NotAllowed();

        TrainingProgram program;
        try
        {
            program = TrainingProgram.Create(companyId.Value, request.Title, request.Description, request.Category, request.Mode,
                request.TrainerName, request.Location, request.StartDate, request.EndDate, request.Capacity, request.AllowSelfEnrol);
        }
        catch (DomainException e)
        {
            return ApiResponse<TrainingProgramDetailDto>.Fail(e.Message);
        }
        await _training.AddAsync(program, cancellationToken);
        return await SavedAsync(program, actor, TrainingMessages.ProgramCreated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(UpdateTrainingProgramCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var program = await _training.GetDetailAsync(await _ids.IdOrNoMatchAsync<TrainingProgram>(request.Id, cancellationToken), cancellationToken);
        if (program == null || !actor.CanSee(program)) return NotFound();
        if (!actor.Actions(program, Today).Edit) return NotAllowed();
        if (request.Capacity.HasValue && request.Capacity.Value < program.SeatsTaken)
            return FieldFail("capacity", string.Format(TrainingMessages.CapacityBelowEnrolledFormat, program.SeatsTaken));

        try
        {
            program.Update(request.Title, request.Description, request.Category, request.Mode, request.TrainerName, request.Location,
                request.StartDate, request.EndDate, request.Capacity, request.AllowSelfEnrol);
        }
        catch (DomainException e)
        {
            return ApiResponse<TrainingProgramDetailDto>.Fail(e.Message);
        }
        return await SavedAsync(program, actor, TrainingMessages.ProgramUpdated, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<TrainingProgramDetailDto>> Handle(MoveTrainingProgramCommand request, CancellationToken cancellationToken)
    {
        var actor = await _actors.ResolveAsync(cancellationToken);
        var program = await _training.GetDetailAsync(await _ids.IdOrNoMatchAsync<TrainingProgram>(request.Id, cancellationToken), cancellationToken);
        if (program == null || !actor.CanSee(program)) return NotFound();

        var today = Today;
        var can = actor.Actions(program, today);
        var (allowed, apply, message) = request.Move switch
        {
            TrainingProgramMove.Publish => (can.Publish, (Action)program.Publish, TrainingMessages.ProgramPublished),
            TrainingProgramMove.Complete => (can.Complete, () => program.Complete(today, _clock.UtcNow), TrainingMessages.ProgramCompleted),
            _ => (can.Cancel, () => program.Cancel(request.Reason ?? string.Empty), TrainingMessages.ProgramCancelled)
        };
        if (request.Move == TrainingProgramMove.Complete && program.Status == TrainingProgramStatus.Open && today < program.StartDate)
            return ApiResponse<TrainingProgramDetailDto>.Fail(TrainingMessages.NotStartedYet);
        if (!allowed) return NotAllowed();

        try
        {
            apply();
        }
        catch (DomainException e)
        {
            return ApiResponse<TrainingProgramDetailDto>.Fail(e.Message);
        }
        return await SavedAsync(program, actor, message, cancellationToken);
    }
}
