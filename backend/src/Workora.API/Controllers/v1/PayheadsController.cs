using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Payroll.Commands;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Application.Features.Payroll.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Controller for managing salary payheads and earning/deduction components.
/// </summary>
[ApiController]
[Route("api/v1/payheads")]
[RequiresModule(ModuleCodes.SalaryStructure)]
public class PayheadsController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="PayheadsController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public PayheadsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Payheads
    /// <summary>
    /// Retrieves list of salary payheads.
    /// </summary>
    /// <param name="companyId">Optional company filter.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>List of payhead components.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Salary.View)]
    public async Task<ApiResponse<IReadOnlyList<PayheadDto>>> GetPayheads([FromQuery] int? companyId = null, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetPayheadsListQuery(companyId), cancellationToken);

    /// <summary>
    /// Creates a new salary payhead / component.
    /// </summary>
    /// <param name="command">Payhead creation payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Created payhead component.</returns>
    [HttpPost]
    [Authorize(Policy = PolicyNames.Salary.Manage)]
    public async Task<ApiResponse<PayheadDto>> CreatePayhead([FromBody] CreatePayheadCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Updates an existing salary payhead / component.
    /// </summary>
    /// <param name="id">The payhead ID.</param>
    /// <param name="command">Payhead update payload.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>Updated payhead component.</returns>
    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Salary.Manage)]
    public async Task<ApiResponse<PayheadDto>> UpdatePayhead(int id, [FromBody] UpdatePayheadCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command with { Id = id }, cancellationToken);

    #endregion
}
