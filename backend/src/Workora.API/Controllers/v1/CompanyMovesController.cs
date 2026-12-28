using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.CompanyMoves.Commands;
using Workora.Application.Features.CompanyMoves.DTOs;
using Workora.Application.Features.CompanyMoves.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Moving an employee to another company of the organization (an exit and a rehire, linked), and the person's records across companies.
/// </summary>
[ApiController]
[Route("api/v1/employees/{id:guid}")]
[RequiresModule(ModuleCodes.Lifecycle)]
public class CompanyMovesController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompanyMovesController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public CompanyMovesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Company moves
    /// <summary>
    /// The companies the employee may move to, with their departments, designations, branches, managers and salary structures, the dates
    /// allowed, and what stops the move.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The move options.</returns>
    [HttpGet("move-options")]
    [Authorize(Policy = PolicyNames.Employees.Transfer)]
    public async Task<ApiResponse<CompanyMoveOptionsDto>> GetMoveOptions(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCompanyMoveOptionsQuery(id), cancellationToken);

    /// <summary>
    /// Moves the employee to another company: this record ends the day before the move date and a new record, with a new employee code,
    /// starts in the other company on it.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="body">The company, date, placement, optional salary and the reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new record.</returns>
    [HttpPost("move-company")]
    [Authorize(Policy = PolicyNames.Employees.Transfer)]
    public async Task<ApiResponse<CompanyMoveResultDto>> MoveCompany(Guid id, [FromBody] MoveEmployeeToCompanyRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MoveEmployeeToCompanyCommand(id, body.TargetCompanyId, body.MoveDate, body.DepartmentId, body.DesignationId,
            body.BranchId, body.ManagerId, body.SalaryStructureId, body.BaseSalary, body.Reason), cancellationToken);

    /// <summary>
    /// The person's records across the companies the caller can see, oldest first.
    /// </summary>
    /// <param name="id">The employee ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The records.</returns>
    [HttpGet("records")]
    [Authorize(Policy = PolicyNames.Employees.View)]
    public async Task<ApiResponse<IReadOnlyList<EmployeeRecordDto>>> GetRecords(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetEmployeeRecordsQuery(id), cancellationToken);
    #endregion
}
