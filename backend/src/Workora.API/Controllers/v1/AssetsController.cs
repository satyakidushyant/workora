using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Assets;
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
    [Authorize(Policy = "assets.view")]
    public Task<ApiResponse<AssetPageDto>> GetList([FromQuery] GetAssetsQuery query) => _mediator.Send(query);

    /// <summary>Categories in use.</summary>
    [HttpGet("categories")]
    [Authorize(Policy = "assets.view")]
    public Task<ApiResponse<IReadOnlyList<string>>> GetCategories([FromQuery] int? companyId) => _mediator.Send(new GetAssetCategoriesQuery(companyId));

    /// <summary>The signed-in employee's assets, current and past.</summary>
    [HttpGet("me")]
    [Authorize(Policy = "assets.self")]
    public Task<ApiResponse<IReadOnlyList<MyAssetDto>>> GetMine() => _mediator.Send(new GetMyAssetsQuery());

    /// <summary>An asset with its hand-over history.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "assets.view")]
    public Task<ApiResponse<AssetDetailDto>> Get(int id) => _mediator.Send(new GetAssetQuery(id));

    /// <summary>Registers an asset.</summary>
    [HttpPost]
    [Authorize(Policy = "assets.manage")]
    public Task<ApiResponse<AssetDetailDto>> Create([FromBody] CreateAssetCommand command) => _mediator.Send(command);

    /// <summary>Changes an asset's details.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "assets.manage")]
    public Task<ApiResponse<AssetDetailDto>> Update(int id, [FromBody] UpdateAssetCommand command) => _mediator.Send(command with { Id = id });

    /// <summary>Hands an available asset to an employee.</summary>
    [HttpPost("{id:int}/assign")]
    [Authorize(Policy = "assets.manage")]
    public Task<ApiResponse<AssetDetailDto>> Assign(int id, [FromBody] AssignAssetRequest body) =>
        _mediator.Send(new AssignAssetCommand(id, body.EmployeeId, body.AssignedDate, body.Notes));

    /// <summary>Takes an asset back, optionally straight to repair.</summary>
    [HttpPost("{id:int}/return")]
    [Authorize(Policy = "assets.manage")]
    public Task<ApiResponse<AssetDetailDto>> Return(int id, [FromBody] ReturnAssetRequest body) =>
        _mediator.Send(new ReturnAssetCommand(id, body.ReturnedDate, body.Condition, body.NeedsRepair));

    /// <summary>Sends an available asset for repair.</summary>
    [HttpPost("{id:int}/repair")]
    [Authorize(Policy = "assets.manage")]
    public Task<ApiResponse<AssetDetailDto>> Repair(int id) => _mediator.Send(new ChangeAssetStatusCommand(id, AssetStatusChange.Repair));

    /// <summary>The asset is back from repair.</summary>
    [HttpPost("{id:int}/repaired")]
    [Authorize(Policy = "assets.manage")]
    public Task<ApiResponse<AssetDetailDto>> Repaired(int id) => _mediator.Send(new ChangeAssetStatusCommand(id, AssetStatusChange.Repaired));

    /// <summary>Takes an asset out of use for good.</summary>
    [HttpPost("{id:int}/retire")]
    [Authorize(Policy = "assets.manage")]
    public Task<ApiResponse<AssetDetailDto>> Retire(int id) => _mediator.Send(new ChangeAssetStatusCommand(id, AssetStatusChange.Retire));
}
