using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.Application.Features.SystemSettings.Commands;
using Workora.Application.Features.SystemSettings.DTOs;
using Workora.Application.Features.SystemSettings.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The active company's settings: the rules other modules read (overtime pay rate, expense and loan limits, offer link days).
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

    #region Company settings
    /// <summary>
    /// Gets the active company's settings by group, each with its value, default and bounds.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The settings and whether the caller may change them.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Settings.View)]
    public async Task<ApiResponse<CompanySettingsDto>> GetSettings(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCompanySettingsQuery(), cancellationToken);

    /// <summary>
    /// Changes some of the active company's settings; a null value puts a setting back to its default. All are saved or none.
    /// </summary>
    /// <param name="command">The new values.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The settings after saving.</returns>
    [HttpPut]
    [Authorize(Policy = PolicyNames.Settings.Manage)]
    public async Task<ApiResponse<CompanySettingsDto>> UpdateSettings([FromBody] UpdateCompanySettingsCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    #endregion
}
