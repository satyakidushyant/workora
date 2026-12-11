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
/// The active company's holiday calendar (company-wide and branch holidays) and its weekly days off, which leave days are
/// counted against. Everyone with <c>holidays.view</c> reads them; <c>holidays.manage</c> changes them.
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
    /// Gets a year's holidays with the weekly days off. Without a branch, people who manage the calendar get every holiday and
    /// everyone else gets the company-wide holidays and their own branch's.
    /// </summary>
    /// <param name="year">The year, 2000 to 2100.</param>
    /// <param name="branchId">Only company-wide holidays and this branch's.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The holidays by date, the weekly days off and whether the caller may change them.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Holidays.View)]
    public async Task<ApiResponse<HolidayCalendarDto>> GetHolidays([FromQuery] int year, [FromQuery] Guid? branchId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetHolidaysQuery(year, branchId), cancellationToken);

    /// <summary>
    /// Gets one holiday of the active company.
    /// </summary>
    /// <param name="id">The holiday id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The holiday.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Holidays.View)]
    public async Task<ApiResponse<HolidayDto>> GetHoliday(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetHolidayQuery(id), cancellationToken);

    /// <summary>
    /// Adds a holiday for the whole company or one branch. A holiday on the same date for some of the same people is refused.
    /// </summary>
    /// <param name="command">Name, date, kind (1 public, 2 optional, 3 company), branch (none for everyone) and note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The holiday added.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<HolidayDto>> CreateHoliday([FromBody] CreateHolidayCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes a holiday.
    /// </summary>
    /// <param name="id">The holiday id.</param>
    /// <param name="request">Name, date, kind, branch and note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The holiday as saved.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<HolidayDto>> UpdateHoliday(Guid id, [FromBody] HolidayRequest request, CancellationToken cancellationToken = default)
        => await _mediator.Send(new UpdateHolidayCommand(id, request.Name, request.Date, request.Type, request.BranchId, request.Description), cancellationToken);

    /// <summary>
    /// Removes a holiday. Leave already approved is not counted again.
    /// </summary>
    /// <param name="id">The holiday id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when removed.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<bool>> DeleteHoliday(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteHolidayCommand(id), cancellationToken);

    /// <summary>
    /// Adds up to 100 holidays at once. Ones that clash with a holiday already there, or with another in the list, are skipped and listed.
    /// </summary>
    /// <param name="command">The holidays.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>How many were added and which were skipped, and why.</returns>
    [HttpPost("import")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<HolidayImportResultDto>> ImportHolidays([FromBody] ImportHolidaysCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion

    #region Weekly days off

    /// <summary>
    /// Gets the active company's weekly days off (Sunday when nothing is set).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The days (0 Sunday to 6 Saturday) and whether the 2nd and 4th Saturdays are off.</returns>
    [HttpGet("/api/v1/weekly-offs")]
    [Authorize(Policy = PolicyNames.Holidays.View)]
    public async Task<ApiResponse<WeeklyOffDto>> GetWeeklyOff(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetWeeklyOffQuery(), cancellationToken);

    /// <summary>
    /// Sets the active company's weekly days off; leave applied for from then on counts them.
    /// </summary>
    /// <param name="command">One to six days, and whether the 2nd and 4th Saturdays are off (not with Saturday every week).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The days as saved.</returns>
    [HttpPut("/api/v1/weekly-offs")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<WeeklyOffDto>> UpdateWeeklyOff([FromBody] UpdateWeeklyOffCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Gets the company's weekly days off and its weekly-off policies with the branches that follow them.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The company's weekly days off and policies.</returns>
    [HttpGet("/api/v1/weekly-off-policies")]
    [Authorize(Policy = PolicyNames.Holidays.View)]
    public async Task<ApiResponse<WeeklyOffPoliciesDto>> GetWeeklyOffPolicies(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetWeeklyOffPoliciesQuery(), cancellationToken);

    /// <summary>
    /// Adds a weekly-off policy and assigns it to branches (taking them from any other policy).
    /// </summary>
    /// <param name="command">The policy's name, days and branches.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new policy.</returns>
    [HttpPost("/api/v1/weekly-off-policies")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<WeeklyOffPolicyDto>> CreateWeeklyOffPolicy([FromBody] CreateWeeklyOffPolicyCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes a weekly-off policy and its branches; branches left out follow the company's weekly days off again.
    /// </summary>
    /// <param name="id">The policy.</param>
    /// <param name="command">The policy's name, days and branches.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The saved policy.</returns>
    [HttpPut("/api/v1/weekly-off-policies/{id:guid}")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<WeeklyOffPolicyDto>> UpdateWeeklyOffPolicy(Guid id, [FromBody] UpdateWeeklyOffPolicyCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Removes a weekly-off policy; its branches follow the company's weekly days off again.
    /// </summary>
    /// <param name="id">The policy.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>True when removed.</returns>
    [HttpDelete("/api/v1/weekly-off-policies/{id:guid}")]
    [Authorize(Policy = PolicyNames.Holidays.Manage)]
    public async Task<ApiResponse<bool>> DeleteWeeklyOffPolicy(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new DeleteWeeklyOffPolicyCommand(id), cancellationToken);

    #endregion
}
