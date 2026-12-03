using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Assets.Commands;
using Workora.Application.Features.Assets.Common;
using Workora.Application.Features.Assets.DTOs;
using Workora.Application.Features.Assets.Queries;
using Workora.Shared.Constants;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>Company assets: inventory, hand-overs, repair and retirement, and the employee's own assets.</summary>
[ApiController]
[Route("api/v1/assets")]
[RequiresModule(ModuleCodes.Assets)]
public class AssetsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Initializes a new instance of the <see cref="AssetsController"/> class.</summary>
    public AssetsController(IMediator mediator) => _mediator = mediator;

    /// <summary>The company's assets (status, category, holder and search filters) with counts by status.</summary>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Assets.View)]
    public async Task<ApiResponse<AssetPageDto>> GetList([FromQuery] GetAssetsQuery query, CancellationToken cancellationToken = default) => await _mediator.Send(query, cancellationToken);

    /// <summary>Categories in use.</summary>
    [HttpGet("categories")]
    [Authorize(Policy = PolicyNames.Assets.View)]
    public async Task<ApiResponse<IReadOnlyList<string>>> GetCategories([FromQuery] int? companyId, CancellationToken cancellationToken = default) => await _mediator.Send(new GetAssetCategoriesQuery(companyId), cancellationToken);

    /// <summary>The signed-in employee's assets, current and past.</summary>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Assets.Self)]
    public async Task<ApiResponse<IReadOnlyList<MyAssetDto>>> GetMine(CancellationToken cancellationToken = default) => await _mediator.Send(new GetMyAssetsQuery(), cancellationToken);

    /// <summary>An asset with its hand-over history.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Assets.View)]
    public async Task<ApiResponse<AssetDetailDto>> Get(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new GetAssetQuery(id), cancellationToken);

    /// <summary>Registers an asset.</summary>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Create([FromBody] CreateAssetCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command, cancellationToken);

    /// <summary>Changes an asset's details.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Update(int id, [FromBody] UpdateAssetCommand command, CancellationToken cancellationToken = default) => await _mediator.Send(command with { Id = id }, cancellationToken);

    /// <summary>Hands an available asset to an employee.</summary>
    [HttpPost("{id:int}/assign")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Assign(int id, [FromBody] AssignAssetRequest body, CancellationToken cancellationToken = default) =>
        await _mediator.Send(new AssignAssetCommand(id, body.EmployeeId, body.AssignedDate, body.Notes), cancellationToken);

    /// <summary>Takes an asset back, optionally straight to repair.</summary>
    [HttpPost("{id:int}/return")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Return(int id, [FromBody] ReturnAssetRequest body, CancellationToken cancellationToken = default) =>
        await _mediator.Send(new ReturnAssetCommand(id, body.ReturnedDate, body.Condition, body.NeedsRepair), cancellationToken);

    /// <summary>Sends an available asset for repair.</summary>
    [HttpPost("{id:int}/repair")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Repair(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new ChangeAssetStatusCommand(id, AssetStatusChange.Repair), cancellationToken);

    /// <summary>The asset is back from repair.</summary>
    [HttpPost("{id:int}/repaired")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Repaired(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new ChangeAssetStatusCommand(id, AssetStatusChange.Repaired), cancellationToken);

    /// <summary>Takes an asset out of use for good.</summary>
    [HttpPost("{id:int}/retire")]
    [Authorize(Policy = PolicyNames.Assets.Manage)]
    public async Task<ApiResponse<AssetDetailDto>> Retire(int id, CancellationToken cancellationToken = default) => await _mediator.Send(new ChangeAssetStatusCommand(id, AssetStatusChange.Retire), cancellationToken);
}
