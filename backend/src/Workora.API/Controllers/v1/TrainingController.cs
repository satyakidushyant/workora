using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Training.Commands;
using Workora.Application.Features.Training.DTOs;
using Workora.Application.Features.Training.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for employee learning and professional development training programs.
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
    /// Gets a paginated list of training programs.
    /// </summary>
    /// <param name="query">Pagination and company filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of programs.</returns>
    [HttpGet("programs")]
    [Authorize(Policy = PolicyNames.Training.View)]
    public async Task<ApiResponse<PagedResponse<TrainingProgramDto>>> GetPrograms([FromQuery] GetTrainingProgramsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets details of a specific training program.
    /// </summary>
    /// <param name="id">The program ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The training program details.</returns>
    [HttpGet("programs/{id:int}")]
    [Authorize(Policy = PolicyNames.Training.View)]
    public async Task<ApiResponse<TrainingProgramDto>> GetProgramById(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetTrainingProgramByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new corporate training course.
    /// </summary>
    /// <param name="command">The creation command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created program.</returns>
    [HttpPost("programs")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingProgramDto>> CreateProgram([FromBody] CreateTrainingProgramCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Enrollments
    /// <summary>
    /// Enrolls an employee in a training program.
    /// </summary>
    /// <param name="command">The enrollment command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The enrollment confirmation.</returns>
    [HttpPost("enroll")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingEnrollmentDto>> Enroll([FromBody] EnrollInTrainingCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Marks an employee's training program as completed.
    /// </summary>
    /// <param name="id">The enrollment ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated enrollment record.</returns>
    [HttpPatch("enrollments/{id:int}/complete")]
    [Authorize(Policy = PolicyNames.Training.Manage)]
    public async Task<ApiResponse<TrainingEnrollmentDto>> CompleteEnrollment(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CompleteTrainingEnrollmentCommand(id), cancellationToken);

    #endregion
}
