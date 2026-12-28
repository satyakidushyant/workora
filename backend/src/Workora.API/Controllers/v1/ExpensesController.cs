using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.API.Extensions;
using Workora.API.Filters;
using Workora.API.Models;
using Workora.Application.Features.Expenses.Commands;
using Workora.Application.Features.Expenses.DTOs;
using Workora.Application.Features.Expenses.Queries;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Authorization;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Responses;

namespace Workora.API.Controllers.v1;

/// <summary>
/// Expense claims: submission with a receipt, manager and finance review, and reimbursement through payroll.
/// </summary>
[ApiController]
[Route("api/v1/expenses")]
[RequiresModule(ModuleCodes.Expenses)]
public class ExpensesController : ControllerBase
{
    private const long MaxRequestBytes = ExpenseLimits.MaxReceiptBytes + (1024 * 1024);

    private readonly IMediator _mediator;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExpensesController"/> class.
    /// </summary>
    /// <param name="mediator">The mediator instance.</param>
    public ExpensesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    #region Expense claims
    /// <summary>
    /// Lists claims the caller reviews: a manager sees their direct reports' claims, finance sees all.
    /// </summary>
    /// <param name="query">The filters and page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with a page of expense claims.</returns>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Expenses.View)]
    public async Task<ApiResponse<PagedResponse<ExpenseClaimDto>>> GetClaims([FromQuery] GetExpenseClaimsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets a claim the caller may see.
    /// </summary>
    /// <param name="id">The expense claim ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the expense claim.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.Expenses.View)]
    public async Task<ApiResponse<ExpenseClaimDto>> GetClaim(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetExpenseClaimByIdQuery(id), cancellationToken);

    /// <summary>
    /// Lists the signed-in employee's claims.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the caller's expense claims.</returns>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Expenses.Submit)]
    public async Task<ApiResponse<IReadOnlyList<ExpenseClaimDto>>> GetMyClaims(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyExpenseClaimsQuery(), cancellationToken);

    /// <summary>
    /// The signed-in employee submits a claim, with an optional receipt (PDF or image).
    /// </summary>
    /// <param name="form">The claim details and the receipt file.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the expense claim.</returns>
    [HttpPost("me")]
    [Authorize(Policy = PolicyNames.Expenses.Submit)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ApiResponse<ExpenseClaimDto>> Submit([FromForm] SubmitExpenseClaimForm form, CancellationToken cancellationToken = default)
        => await _mediator.Send(new SubmitExpenseClaimCommand(form.Category, form.ExpenseDate, form.Amount, form.MerchantName, form.Description ?? string.Empty, form.Receipt.ToOptionalUploadedFile()), cancellationToken);

    /// <summary>
    /// The signed-in employee withdraws their own claim while it still waits for a decision.
    /// </summary>
    /// <param name="id">The request ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the result.</returns>
    [HttpPost("me/{id:guid}/withdraw")]
    [Authorize(Policy = PolicyNames.Expenses.Submit)]
    public async Task<ApiResponse<ExpenseClaimDto>> Withdraw(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new WithdrawExpenseClaimCommand(id), cancellationToken);

    /// <summary>
    /// Downloads a claim's receipt. Open to the claimant and to anyone who can see the claim.
    /// </summary>
    /// <param name="id">The expense claim ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("{id:guid}/receipt")]
    [Authorize]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, ContentTypes.Pdf, ContentTypes.Jpeg, ContentTypes.Png)]
    public async Task<IActionResult> GetReceipt(Guid id, CancellationToken cancellationToken = default)
        => this.ToFileResult(await _mediator.Send(new GetExpenseReceiptQuery(id), cancellationToken));

    /// <summary>
    /// The reporting manager approves a submitted claim.
    /// </summary>
    /// <param name="id">The expense claim ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the expense claim.</returns>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PolicyNames.Expenses.Approve)]
    public async Task<ApiResponse<ExpenseClaimDto>> ManagerApprove(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.ManagerApprove, null), cancellationToken);

    /// <summary>
    /// Finance approves a claim for reimbursement in the next payroll.
    /// </summary>
    /// <param name="id">The expense claim ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the expense claim.</returns>
    [HttpPost("{id:guid}/finance-approve")]
    [Authorize(Policy = PolicyNames.Expenses.Finance)]
    public async Task<ApiResponse<ExpenseClaimDto>> FinanceApprove(Guid id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.FinanceApprove, null), cancellationToken);

    /// <summary>
    /// Rejects a claim with a reason. Allowed for the claimant's manager (submitted claims) and finance (unpaid claims).
    /// </summary>
    /// <param name="id">The expense claim ID.</param>
    /// <param name="body">The reason for rejecting it.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An API response with the expense claim.</returns>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = PolicyNames.Expenses.View)]
    public async Task<ApiResponse<ExpenseClaimDto>> Reject(Guid id, [FromBody] RejectExpenseRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.Reject, body.Reason), cancellationToken);

    #endregion
}
