using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Assets.Commands;
using Workora.Application.Features.Assets.DTOs;
using Workora.Application.Features.Assets.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Company assets: inventory, hand-overs, repair and retirement, and the employee's own assets.</summary>
[ApiController]
[Route("api/v1/assets")]
[RequiresModule(ModuleCodes.Assets)]
public class AssetsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="AssetsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public AssetsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Assets
    /// <summary>
    /// The company's assets (status, category, holder and search filters) with counts by status.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of assets.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Assets.View)]
    public async Task<ApiResponse<AssetPageDto>> GetList([FromQuery] GetAssetsQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Categories in use.
    /// </summary>
    /// <param name="companyId">The company (defaults to the active company).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the category names.</returns>
    [HttpGet("categories")]
    [Authorize(Policy = PolicyNames.Assets.View)]
    public async Task<ApiResponse<IReadOnlyList<string>>> GetCategories([FromQuery] Guid? companyId, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAssetCategoriesQuery(companyId), cancellationToken);

    /// <summary>
    /// The signed-in employee's assets, current and past.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the assets the caller holds.</returns>
    /// <summary>The company's repair log: open repairs, or those sent in a year, with their cost.</summary>
    /// <param name="companyId">Company; the active one when omitted.</param>
    /// <param name="openOnly">Only repairs still open.</param>
    /// <param name="year">Year the repairs were sent; all years when omitted.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("repairs")]
    [Authorize(Policy = PolicyNames.Assets.View)]
    public async Task<ApiResponse<AssetRepairLogDto>> GetRepairs([FromQuery] Guid? companyId, [FromQuery] bool openOnly = false, [FromQuery] int? year = null,
        CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAssetRepairsQuery(companyId, openOnly, year), cancellationToken);

    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Assets.Self)]
    public async Task<ApiResponse<IReadOnlyList<MyAssetDto>>> GetMine(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyAssetsQuery(), cancellationToken);

    /// <summary>
    /// An asset with its hand-over history.
    /// </summary>
    /// <param name="id">The asset ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the asset and its history.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Assets.View)]
    public async Task<ApiResponse<AssetDetailDto>> Get(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetAssetQuery(id), cancellationToken);

    /// <summary>
    /// Registers an asset.
    /// </summary>
    /// <param name="command">The asset details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the asset and its history.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Create([FromBody] CreateAssetCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Changes an asset's details.
    /// </summary>
    /// <param name="id">The asset ID.</param>
    /// <param name="command">The asset details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the asset and its history.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Update(Guid id, [FromBody] UpdateAssetCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>
    /// Hands an available asset to an employee.
    /// </summary>
    /// <param name="id">The asset ID.</param>
    /// <param name="body">The employee and hand-over details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the asset and its history.</returns>
    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Assign(Guid id, [FromBody] AssignAssetRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new AssignAssetCommand(id, body.EmployeeId, body.AssignedDate, body.Notes), cancellationToken);

    /// <summary>
    /// Takes an asset back, optionally straight to repair.
    /// </summary>
    /// <param name="id">The asset ID.</param>
    /// <param name="body">The employee and hand-over details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the asset and its history.</returns>
    [HttpPost("{id:guid}/return")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Return(Guid id, [FromBody] ReturnAssetRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReturnAssetCommand(id, body.ReturnedDate, body.Condition, body.NeedsRepair), cancellationToken);

    /// <summary>Sends an available asset for repair or maintenance, logging the day, what is wrong and who repairs it.</summary>
    /// <param name="id">The asset.</param>
    /// <param name="body">Day sent, issue and optional vendor.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:guid}/repair")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Repair(Guid id, [FromBody] SendAssetToRepairRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SendAssetToRepairCommand(id, body.SentDate, body.Issue, body.Vendor), cancellationToken);

    /// <summary>Brings an asset back from repair into stock, logging the day, cost and a note.</summary>
    /// <param name="id">The asset.</param>
    /// <param name="body">Day back, optional vendor, cost and note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:guid}/repaired")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Repaired(Guid id, [FromBody] CompleteAssetRepairRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new CompleteAssetRepairCommand(id, body.ReturnedDate, body.Vendor, body.Cost, body.Notes), cancellationToken);

    /// <summary>Retires an asset that is not with anyone; a repair still open is closed as written off.</summary>
    /// <param name="id">The asset.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:guid}/retire")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Retire(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RetireAssetCommand(id), cancellationToken);

    #endregion
}
