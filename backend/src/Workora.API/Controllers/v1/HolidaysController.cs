using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Holidays.Commands;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Holidays.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing the company and regional annual holiday calendar.
/// </summary>
[ApiController]
[Route("api/v1/holidays")]
[RequiresModule(ModuleCodes.Holidays)]
public class HolidaysController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="HolidaysController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public HolidaysController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Holidays
    /// <summary>
    /// Gets the list of holidays for a specific year and optional branch.
    /// </summary>
    /// <param name="year">The calendar year (defaults to current year).</param>
    /// <param name="branchId">Optional branch identifier.</param>
    /// <param name="companyId">Optional company identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of holidays.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Holidays.View)]
    public async Task<ApiResponse<IReadOnlyList<HolidayDto>>> GetHolidays([FromQuery] int year, [FromQuery] int? branchId = null, [FromQuery] int? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetHolidaysListQuery(year, branchId, companyId), cancellationToken);

    /// <summary>
    /// Gets detailed information for a single holiday.
    /// </summary>
    /// <param name="id">The holiday ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The holiday details.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Holidays.View)]
    public async Task<ApiResponse<HolidayDto>> GetHolidayById(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetHolidayByIdQuery(id), cancellationToken);

    /// <summary>
    /// Creates a new holiday entry.
    /// </summary>
    /// <param name="command">The create holiday command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The newly created holiday.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<HolidayDto>> CreateHoliday([FromBody] CreateHolidayCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing holiday entry.
    /// </summary>
    /// <param name="id">The holiday ID.</param>
    /// <param name="command">The update holiday command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated holiday.</returns>
    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<HolidayDto>> UpdateHoliday(int id, [FromBody] UpdateHolidayCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Deletes a holiday entry.
    /// </summary>
    /// <param name="id">The holiday ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<bool>> DeleteHoliday(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteHolidayCommand(id), cancellationToken);

    /// <summary>
    /// Bulk imports annual holiday entries.
    /// </summary>
    /// <param name="command">The bulk import payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Number of imported holidays.</returns>
    [HttpPost("import")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<int>> BulkImport([FromBody] BulkImportHolidaysCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets the weekly-off policy for a company.
    /// </summary>
    /// <param name="companyId">The company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Weekly off policy details.</returns>
    [HttpGet("/api/v1/weekly-offs")]
    [Authorize(Policy = PolicyNames.Settings.View)]
    public async Task<ApiResponse<WeeklyOffPolicyDto>> GetWeeklyOffPolicy([FromQuery] int companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetWeeklyOffPolicyQuery(companyId), cancellationToken);

    /// <summary>
    /// Updates the weekly-off policy for a company.
    /// </summary>
    /// <param name="command">The update policy payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Updated weekly off policy.</returns>
    [HttpPut("/api/v1/weekly-offs")]
    [Authorize(Policy = PolicyNames.Settings.Manage)]
    public async Task<ApiResponse<WeeklyOffPolicyDto>> UpdateWeeklyOffPolicy([FromBody] UpdateWeeklyOffPolicyCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
