using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.Companies.Commands;
using Workora.Application.Features.Companies.DTOs;
using Workora.Application.Features.Companies.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing company profiles and corporate details.
/// </summary>
[ApiController]
[Route("api/v1/companies")]
[RequiresModule(ModuleCodes.Company)]
public class CompaniesController : ControllerBase
{
    private const long MaxLogoRequestBytes = CompanyLimits.MaxLogoBytes + (256 * 1024);
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="CompaniesController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public CompaniesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Companies
    /// <summary>
    /// Gets the active company profile.
    /// </summary>
    /// <param name="id">Optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The company profile details.</returns>
    [HttpGet("current")]
    [Authorize(Policy = PolicyNames.Company.View)]
    public async Task<ApiResponse<CompanyDto>> GetCompanyProfile([FromQuery] int? id = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCompanyProfileQuery(id), cancellationToken);

    /// <summary>
    /// Updates the company profile information.
    /// </summary>
    /// <param name="command">The company profile update command payload.</param>
    /// <param name="id">Optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated company profile.</returns>
    [HttpPut("current")]
    [Authorize(Policy = PolicyNames.Company.Manage)]
    public async Task<ApiResponse<CompanyDto>> UpdateCompanyProfile([FromBody] UpdateCompanyProfileCommand command, [FromQuery] int? id = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(id.HasValue ? command with { CompanyId = id } : command, cancellationToken);

    /// <summary>
    /// Updates or uploads the company logo.
    /// </summary>
    /// <param name="command">The logo upload command payload.</param>
    /// <param name="id">Optional company ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A confirmation response.</returns>
    [HttpPost("current/logo")]
    [Authorize(Policy = PolicyNames.Company.Manage)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxLogoRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxLogoRequestBytes)]
    public async Task<ApiResponse<CompanyDto>> UploadCompanyLogo([FromForm] CompanyLogoForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetCompanyLogoCommand(form.File.ToUploadedFile()), cancellationToken);

    [HttpDelete("current/logo")]
    [Authorize(Policy = PolicyNames.Company.Manage)]
    public async Task<ApiResponse<CompanyDto>> RemoveCompanyLogo(CancellationToken cancellationToken = default)
        => await _mediator.Send(new RemoveCompanyLogoCommand(), cancellationToken);

    [HttpGet("current/logo")]
    [Authorize(Policy = PolicyNames.Company.View)]
    public async Task<IActionResult> GetCompanyLogo(CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetCompanyLogoQuery(), cancellationToken));

    /// <summary>
    /// Creates a company in the caller's organization.
    /// </summary>
    /// <param name="command">The new company's details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created company.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Company.Create)]
    public async Task<ApiResponse<CompanyDto>> CreateCompany([FromBody] CreateCompanyCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Lists the companies of the organization the caller may see.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A list of companies.</returns>
    [HttpPost("{uuid:guid}/deactivate")]
    [Authorize(Policy = PolicyNames.Company.Create)]
    public async Task<ApiResponse<CompanyDto>> DeactivateCompany(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetCompanyActiveCommand(uuid, false), cancellationToken);

    [HttpPost("{uuid:guid}/reactivate")]
    [Authorize(Policy = PolicyNames.Company.Create)]
    public async Task<ApiResponse<CompanyDto>> ReactivateCompany(Guid uuid, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SetCompanyActiveCommand(uuid, true), cancellationToken);

    [HttpGet]
    [Authorize(Policy = PolicyNames.Company.View)]
    public async Task<ApiResponse<IReadOnlyList<CompanyDto>>> GetCompaniesList(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetCompaniesListQuery(), cancellationToken);

    #endregion
}
