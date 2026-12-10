using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.Application.Features.Recruitment.Commands;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Application.Features.Recruitment.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// The candidate's offer link: read, accept or decline without signing in. The token decides the tenant; it is sent in the body so it stays out of URLs and logs. The module gate lets these calls through, as they carry no tenant.
/// </summary>
[ApiController]
[Route("api/v1/offer-letters")]
[RequiresModule(ModuleCodes.Recruitment)]
public class OfferLettersController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="OfferLettersController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public OfferLettersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Offer letter
    /// <summary>
    /// Gets the offer letter behind a link.
    /// </summary>
    /// <param name="body">The token from the link.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the offer letter.</returns>
    [HttpPost("view")]
    [AllowAnonymous]
    public async Task<ApiResponse<OfferLetterDto>> View([FromBody] OfferLetterRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetOfferLetterQuery(body.Token), cancellationToken);

    /// <summary>
    /// Downloads the offer letter behind a link as a PDF, while the link is valid.
    /// </summary>
    /// <param name="body">The token from the link.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The PDF, or an API response saying why not.</returns>
    [HttpPost("pdf")]
    [AllowAnonymous]
    public async Task<IActionResult> Pdf([FromBody] OfferLetterRequest body, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new DownloadOfferLetterPdfQuery(body.Token), cancellationToken));

    /// <summary>
    /// Accepts the offer behind a link.
    /// </summary>
    /// <param name="body">The token from the link.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the offer letter.</returns>
    [HttpPost("accept")]
    [AllowAnonymous]
    public async Task<ApiResponse<OfferLetterDto>> Accept([FromBody] OfferLetterRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RespondToOfferCommand(body.Token, true, null), cancellationToken);

    /// <summary>
    /// Declines the offer behind a link.
    /// </summary>
    /// <param name="body">The token from the link and an optional reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the offer letter.</returns>
    [HttpPost("decline")]
    [AllowAnonymous]
    public async Task<ApiResponse<OfferLetterDto>> Decline([FromBody] OfferDeclineRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RespondToOfferCommand(body.Token, false, body.Reason), cancellationToken);

    #endregion
}
