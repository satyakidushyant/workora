using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Filters;
using Workora.Application.Features.Loans.Commands;
using Workora.Application.Features.Loans.DTOs;
using Workora.Application.Features.Loans.Queries;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Employee loans and salary advances: requests, review and repayment schedules.
/// </summary>
[ApiController]
[Route("api/v1/loans")]
[RequiresModule(ModuleCodes.Loans)]
public class LoansController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoansController"/> class.
    /// </summary>
    public LoansController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Lists the company's loans, optionally filtered by status.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Loans.View)]
    public async Task<ApiResponse<PagedResponse<LoanDto>>> GetLoans([FromQuery] GetLoansListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets a loan with its repayment schedule.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Loans.View)]
    public async Task<ApiResponse<LoanDto>> GetLoan(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLoanByIdQuery(id), cancellationToken);

    /// <summary>
    /// Lists the signed-in employee's loans with their schedules.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Loans.Apply)]
    public async Task<ApiResponse<IReadOnlyList<LoanDto>>> GetMyLoans(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyLoansQuery(), cancellationToken);

    /// <summary>
    /// The signed-in employee asks for a loan or salary advance.
    /// </summary>
    [HttpPost("me")]
    [Authorize(Policy = PolicyNames.Loans.Apply)]
    public async Task<ApiResponse<LoanDto>> Apply([FromBody] ApplyForLoanCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// Approves a pending request and builds its repayment schedule from the payout date.
    /// </summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = PolicyNames.Loans.Approve)]
    public async Task<ApiResponse<LoanDto>> Approve(int id, [FromBody] ApproveLoanRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ApproveLoanCommand(id, body.DisbursementDate), cancellationToken);

    /// <summary>
    /// Rejects a pending request with a reason.
    /// </summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = PolicyNames.Loans.Approve)]
    public async Task<ApiResponse<LoanDto>> Reject(int id, [FromBody] RejectLoanRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RejectLoanCommand(id, body.Reason), cancellationToken);
}
