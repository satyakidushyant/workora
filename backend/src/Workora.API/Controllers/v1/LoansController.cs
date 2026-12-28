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
    /// <param name="mediator">The mediator instance.</param>
    public LoansController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Loans
    /// <summary>
    /// Lists the company's loans, optionally filtered by status.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of loans.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Loans.View)]
    public async Task<ApiResponse<PagedResponse<LoanDto>>> GetLoans([FromQuery] GetLoansListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets a loan with its repayment schedule.
    /// </summary>
    /// <param name="id">The loan ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the loan.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Loans.View)]
    public async Task<ApiResponse<LoanDto>> GetLoan(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetLoanByIdQuery(id), cancellationToken);

    /// <summary>
    /// Lists the signed-in employee's loans with their schedules.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's loans.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Loans.Apply)]
    public async Task<ApiResponse<IReadOnlyList<LoanDto>>> GetMyLoans(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyLoansQuery(), cancellationToken);

    /// <summary>
    /// The signed-in employee asks for a loan or salary advance.
    /// </summary>
    /// <param name="command">The amount, instalments and reason.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the loan.</returns>
    [HttpPost("me")]
    [Authorize(Policy = PolicyNames.Loans.Apply)]
    public async Task<ApiResponse<LoanDto>> Apply([FromBody] ApplyForLoanCommand command, CancellationToken cancellationToken = default)
        => await _mediator.Send(command, cancellationToken);

    /// <summary>
    /// The signed-in employee withdraws their own loan request while it still waits for a decision.
    /// </summary>
    /// <param name="id">The request ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the result.</returns>
    [HttpPost("me/{id:guid}/withdraw")]
    [Authorize(Policy = PolicyNames.Loans.Apply)]
    public async Task<ApiResponse<LoanDto>> Withdraw(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new WithdrawLoanCommand(id), cancellationToken);

    /// <summary>
    /// Approves a pending request and builds its repayment schedule from the payout date.
    /// </summary>
    /// <param name="id">The loan ID.</param>
    /// <param name="body">The approved amount and instalments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the loan.</returns>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Loans.Approve)]
    public async Task<ApiResponse<LoanDto>> Approve(Guid id, [FromBody] ApproveLoanRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ApproveLoanCommand(id, body.DisbursementDate), cancellationToken);

    /// <summary>
    /// HR has checked a request and sends it to finance, with an optional note (FR-25.5).
    /// </summary>
    /// <param name="id">The loan ID.</param>
    /// <param name="body">A note for finance.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the loan.</returns>
    [HttpPost("{id:guid}/forward")]
    [Authorize(Policy = PolicyNames.Loans.Review)]
    public async Task<ApiResponse<LoanDto>> Forward(Guid id, [FromBody] ForwardLoanRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ForwardLoanCommand(id, body.Note), cancellationToken);

    /// <summary>
    /// Rejects a waiting request with a reason: HR while it waits for HR, finance once HR has sent it on.
    /// </summary>
    /// <param name="id">The loan ID.</param>
    /// <param name="body">The approved amount and instalments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the loan.</returns>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Loans.View)]
    public async Task<ApiResponse<LoanDto>> Reject(Guid id, [FromBody] RejectLoanRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new RejectLoanCommand(id, body.Reason), cancellationToken);

    /// <summary>
    /// Closes an active loan early: what is left was paid off in one go or is written off, and payroll stops
    /// deducting its instalments. The loan must be in the active company and not the caller's own.
    /// </summary>
    /// <param name="id">The loan ID.</param>
    /// <param name="body">How and when it was settled, with a note.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the closed loan.</returns>
    [HttpPost("{id:guid}/settle")]
    [Authorize(Policy = PolicyNames.Loans.Approve)]
    public async Task<ApiResponse<LoanDto>> Settle(Guid id, [FromBody] SettleLoanRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SettleLoanCommand(id, body.Kind, body.SettledOn, body.Note), cancellationToken);

    #endregion
}
