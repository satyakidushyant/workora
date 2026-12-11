using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.FinancialYears.Commands;
using Workora.Application.Features.FinancialYears.DTOs;
using Workora.Application.Features.FinancialYears.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The active company's financial years: add, change, make current, close in order once ended, reopen newest first, remove.
/// The company is always the active one. Reading needs <c>financialyears.view</c>, changes <c>financialyears.manage</c>.
/// </summary>
[ApiController]
[Route("api/v1/financial-years")]
[RequiresModule(ModuleCodes.FinancialYear)]
public class FinancialYearsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="FinancialYearsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public FinancialYearsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Financial years

    /// <summary>
    /// Gets the active company's financial years, newest first, with the current one and the suggested next year.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The years, each with its status and the actions the caller may take.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.FinancialYears.View)]
    public async Task<ApiResponse<FinancialYearListDto>> GetFinancialYears(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetFinancialYearsQuery(), cancellationToken);

    /// <summary>
    /// Gets the active company's current financial year and the year containing today.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Both years; either may be empty.</returns>
    [HttpGet("current")]
    [Authorize(Policy = PolicyNames.FinancialYears.View)]
    public async Task<ApiResponse<CurrentFinancialYearDto>> GetCurrent(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCurrentFinancialYearQuery(), cancellationToken);

    /// <summary>
    /// Adds a financial year: whole months, at most 15, not overlapping another year; it becomes current when asked or when there is none.
    /// </summary>
    /// <param name="command">Name (empty for FY 2026-27), start (1st of a month), end (last day of a month) and whether to make it current.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The year.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.FinancialYears.Manage)]
    public async Task<ApiResponse<FinancialYearDto>> CreateFinancialYear([FromBody] CreateFinancialYearCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes an open year's name and dates.
    /// </summary>
    /// <param name="id">The year id.</param>
    /// <param name="request">Name, start and end.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The year.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.FinancialYears.Manage)]
    public async Task<ApiResponse<FinancialYearDto>> UpdateFinancialYear(Guid id, [FromBody] CreateFinancialYearCommand request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateFinancialYearCommand(id, request.Name, request.StartDate, request.EndDate), cancellationToken);

    /// <summary>
    /// Makes an open year the company's current one.
    /// </summary>
    /// <param name="id">The year id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The year.</returns>
    [HttpPatch("{id:guid}/current")]
    [Authorize(Policy = PolicyNames.FinancialYears.Manage)]
    public async Task<ApiResponse<FinancialYearDto>> MakeCurrent(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new MakeFinancialYearCurrentCommand(id), cancellationToken);

    /// <summary>
    /// Closes a year after its last day, once every earlier year is closed; closing the current year makes the next year current.
    /// </summary>
    /// <param name="id">The year id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The year.</returns>
    [HttpPatch("{id:guid}/close")]
    [Authorize(Policy = PolicyNames.FinancialYears.Manage)]
    public async Task<ApiResponse<FinancialYearDto>> CloseFinancialYear(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CloseFinancialYearCommand(id), cancellationToken);

    /// <summary>
    /// Reopens a closed year when no later year is closed.
    /// </summary>
    /// <param name="id">The year id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The year.</returns>
    [HttpPatch("{id:guid}/reopen")]
    [Authorize(Policy = PolicyNames.FinancialYears.Manage)]
    public async Task<ApiResponse<FinancialYearDto>> Reopen(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReopenFinancialYearCommand(id), cancellationToken);

    /// <summary>
    /// Removes an open year that is not current.
    /// </summary>
    /// <param name="id">The year id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when removed.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.FinancialYears.Manage)]
    public async Task<ApiResponse<bool>> DeleteFinancialYear(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteFinancialYearCommand(id), cancellationToken);

    #endregion
}
