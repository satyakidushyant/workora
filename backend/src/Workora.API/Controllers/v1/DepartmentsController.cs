using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Departments.Commands;
using Workora.Application.Features.Departments.DTOs;
using Workora.Application.Features.Departments.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing organizational departments.
/// </summary>
[ApiController]
[Route("api/v1/departments")]
[RequiresModule(ModuleCodes.Departments)]
public class DepartmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="DepartmentsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public DepartmentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Departments
    /// <summary>
    /// Gets a paginated list of departments.
    /// </summary>
    /// <param name="query">The search and pagination query parameters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A paginated list of departments.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Departments.View)]
    public async Task<ApiResponse<PagedResponse<DepartmentDto>>> GetDepartments([FromQuery] GetDepartmentsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets detailed information for a single department including designations.
    /// </summary>
    /// <param name="id">The department ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The department details.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Departments.View)]
    public async Task<ApiResponse<DepartmentDetailDto>> GetDepartmentById(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetDepartmentByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new department.
    /// </summary>
    /// <param name="command">The create department command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created department.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Departments.Create)]
    public async Task<ApiResponse<DepartmentDto>> CreateDepartment([FromBody] CreateDepartmentCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing department.
    /// </summary>
    /// <param name="id">The department ID.</param>
    /// <param name="command">The update department command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated department.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Departments.Update)]
    public async Task<ApiResponse<DepartmentDto>> UpdateDepartment(Guid id, [FromBody] UpdateDepartmentCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Assigns or updates the department head.
    /// </summary>
    /// <param name="id">The department ID.</param>
    /// <param name="command">The assign head command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated department.</returns>
    [HttpPatch("{id:guid}/assign-head")]
    [Authorize(Policy = PolicyNames.Departments.Update)]
    public async Task<ApiResponse<DepartmentDto>> AssignDepartmentHead(Guid id, [FromBody] AssignDepartmentHeadCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Deletes a department.
    /// </summary>
    /// <param name="id">The department ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Departments.Delete)]
    public async Task<ApiResponse<bool>> DeleteDepartment(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteDepartmentCommand(id), cancellationToken);

    #endregion
}
