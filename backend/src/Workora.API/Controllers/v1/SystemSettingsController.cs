using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Application.Features.SystemSettings.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for corporate configuration key-value pairs (currency, locale, notifications, payroll parameters).
/// </summary>
[ApiController]
[Route("api/v1/settings")]
public class SystemSettingsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="SystemSettingsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public SystemSettingsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region System settings
    /// <summary>
    /// Lists all system configuration parameters for a company.
    /// </summary>
    /// <param name="companyId">The company ID.</param>
    /// <param name="group">Only settings of this group.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of system settings.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Settings.View)]
    public async Task<ApiResponse<IReadOnlyList<SystemSettingDto>>> GetSettings([FromQuery] int companyId, [FromQuery] string? group = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCompanySettingsQuery(companyId, group), cancellationToken);

    /// <summary>
    /// Updates batch configuration settings for a company.
    /// </summary>
    /// <param name="command">The settings update command payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated list of settings.</returns>
    [HttpPut]
    [Authorize(Policy = PolicyNames.Settings.Manage)]
    public async Task<ApiResponse<IReadOnlyList<SystemSettingDto>>> UpdateSettings([FromBody] UpdateCompanySettingsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
