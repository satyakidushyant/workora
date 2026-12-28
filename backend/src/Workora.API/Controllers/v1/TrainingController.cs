using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Training.Commands;
using Workora.Application.Features.Training.DTOs;
using Workora.Application.Features.Training.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Training: the company's programs, who is enrolled, outcomes, and each employee's training.
/// </summary>
[ApiController]
[Route("api/v1/training")]
[RequiresModule(ModuleCodes.Performance)]
public class TrainingController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrainingController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public TrainingController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Programs
    /// <summary>
    /// Lists the active company's training programs with the headline numbers.
    /// </summary>
    /// <param name="query">Status, category, upcoming only, search and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of programs.</returns>
    [HttpGet("programs")]
    [Authorize(Policy = PolicyNames.Training.View)]
    public async Task<ApiResponse<TrainingProgramPageDto>> GetPrograms([FromQuery] GetTrainingProgramsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Creates a draft training program.
    /// </summary>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("programs")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingProgramDetailDto>> CreateProgram([FromBody] TrainingProgramRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CreateTrainingProgramCommand(body.Title, body.Description, body.Category, body.Mode, body.TrainerName, body.Location, body.StartDate, body.EndDate, body.Capacity, body.AllowSelfEnrol), cancellationToken);

    /// <summary>
    /// Gets a program with the enrolments the caller may see and what they may do.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpGet("programs/{id:guid}")]
    [Authorize]
    public async Task<ApiResponse<TrainingProgramDetailDto>> GetProgram(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTrainingProgramQuery(id), cancellationToken);

    /// <summary>
    /// Changes a program that is a draft or open.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="body">The details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPut("programs/{id:guid}")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingProgramDetailDto>> UpdateProgram(Guid id, [FromBody] TrainingProgramRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateTrainingProgramCommand(id, body.Title, body.Description, body.Category, body.Mode, body.TrainerName, body.Location, body.StartDate, body.EndDate, body.Capacity, body.AllowSelfEnrol), cancellationToken);

    /// <summary>
    /// Announces a draft program.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("programs/{id:guid}/publish")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingProgramDetailDto>> PublishProgram(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveTrainingProgramCommand(id, TrainingProgramMove.Publish), cancellationToken);

    /// <summary>
    /// Marks a program as held; everyone still enrolled is marked as completed.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("programs/{id:guid}/complete")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingProgramDetailDto>> CompleteProgram(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveTrainingProgramCommand(id, TrainingProgramMove.Complete), cancellationToken);

    /// <summary>
    /// Cancels a program that is a draft or open.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="body">The reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("programs/{id:guid}/cancel")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingProgramDetailDto>> CancelProgram(Guid id, [FromBody] CancelTrainingProgramRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveTrainingProgramCommand(id, TrainingProgramMove.Cancel, body.Reason), cancellationToken);
    #endregion

    #region Enrolments
    /// <summary>
    /// The employees the caller may nominate for a program: anyone for HR, their own reports for a manager.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="search">Part of a name or employee code.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the employees.</returns>
    [HttpGet("programs/{id:guid}/nominees")]
    [Authorize]
    public async Task<ApiResponse<IReadOnlyList<TrainingNomineeDto>>> GetNominees(Guid id, [FromQuery] string? search, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTrainingNomineesQuery(id, search), cancellationToken);

    /// <summary>
    /// Nominates employees: anyone or a whole department for HR, their own reports for a manager.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="body">The employees and/or the department.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("programs/{id:guid}/nominate")]
    [Authorize]
    public async Task<ApiResponse<TrainingProgramDetailDto>> Nominate(Guid id, [FromBody] NominateForTrainingRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new NominateForTrainingCommand(id, body.EmployeeIds ?? Array.Empty<Guid>(), body.DepartmentId), cancellationToken);

    /// <summary>
    /// Signs the caller up for an open program that takes sign-ups.
    /// </summary>
    /// <param name="id">The program id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("programs/{id:guid}/enrol")]
    [Authorize]
    public async Task<ApiResponse<TrainingProgramDetailDto>> Enrol(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new EnrolInTrainingCommand(id), cancellationToken);

    /// <summary>
    /// Gives up a seat.
    /// </summary>
    /// <param name="enrollmentId">The enrolment id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("enrollments/{enrollmentId:guid}/withdraw")]
    [Authorize]
    public async Task<ApiResponse<TrainingProgramDetailDto>> Withdraw(Guid enrollmentId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new WithdrawFromTrainingCommand(enrollmentId), cancellationToken);

    /// <summary>
    /// Records whether the employee completed the program, with an optional score.
    /// </summary>
    /// <param name="enrollmentId">The enrolment id.</param>
    /// <param name="body">Completed or not, and the score.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("enrollments/{enrollmentId:guid}/outcome")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingProgramDetailDto>> RecordOutcome(Guid enrollmentId, [FromBody] TrainingOutcomeRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RecordTrainingOutcomeCommand(enrollmentId, body.Completed, body.Score), cancellationToken);

    /// <summary>
    /// The employee rates a program they completed.
    /// </summary>
    /// <param name="enrollmentId">The enrolment id.</param>
    /// <param name="body">The rating and an optional comment.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the program.</returns>
    [HttpPost("enrollments/{enrollmentId:guid}/feedback")]
    [Authorize]
    public async Task<ApiResponse<TrainingProgramDetailDto>> GiveFeedback(Guid enrollmentId, [FromBody] TrainingFeedbackRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GiveTrainingFeedbackCommand(enrollmentId, body.Rating, body.Comment), cancellationToken);
    #endregion

    #region People
    /// <summary>
    /// The caller's programs and the open programs they can sign up for.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's training.</returns>
    [HttpGet("me")]
    [Authorize]
    public async Task<ApiResponse<MyTrainingDto>> GetMine(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyTrainingQuery(), cancellationToken);

    /// <summary>
    /// An employee's training history, for HR and their manager.
    /// </summary>
    /// <param name="employeeId">The employee id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the employee's programs.</returns>
    [HttpGet("employee/{employeeId:guid}")]
    [Authorize]
    public async Task<ApiResponse<IReadOnlyList<TrainingRecordDto>>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeTrainingQuery(employeeId), cancellationToken);
    #endregion
}
