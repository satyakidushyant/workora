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
/// Controller for managing financial year configurations.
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
    /// Lists all financial years for the company.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of financial years.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Settings.View)]
    public async Task<ApiResponse<IReadOnlyList<FinancialYearDto>>> GetFinancialYears(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetFinancialYearsListQuery(), cancellationToken);

    /// <summary>
    /// Creates a new financial year.
    /// </summary>
    /// <param name="command">The financial year details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created financial year.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Settings.Manage)]
    public async Task<ApiResponse<FinancialYearDto>> CreateFinancialYear([FromBody] CreateFinancialYearCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Closes a financial year, preventing further edits.
    /// </summary>
    /// <param name="id">The financial year ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated financial year.</returns>
    [HttpPatch("{id:int}/close")]
    [Authorize(Policy = PolicyNames.Settings.Manage)]
    public async Task<ApiResponse<FinancialYearDto>> CloseFinancialYear(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CloseFinancialYearCommand(id), cancellationToken);

    #endregion
}
