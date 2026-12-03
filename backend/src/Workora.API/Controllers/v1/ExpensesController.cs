using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Workora.API.Filters;
using Workora.Application.Features.Expenses;
using Workora.Domain.Enums;
using Workora.Shared.Constants;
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
    public ExpensesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Lists claims the caller reviews: a manager sees their direct reports' claims, finance sees all.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PolicyNames.Expenses.View)]
    public async Task<ApiResponse<PagedResponse<ExpenseClaimDto>>> GetClaims([FromQuery] GetExpenseClaimsListQuery query, CancellationToken cancellationToken = default)
        => await _mediator.Send(query, cancellationToken);

    /// <summary>
    /// Gets a claim the caller may see.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PolicyNames.Expenses.View)]
    public async Task<ApiResponse<ExpenseClaimDto>> GetClaim(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetExpenseClaimByIdQuery(id), cancellationToken);

    /// <summary>
    /// Lists the signed-in employee's claims.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = PolicyNames.Expenses.Submit)]
    public async Task<ApiResponse<IReadOnlyList<ExpenseClaimDto>>> GetMyClaims(CancellationToken cancellationToken = default)
        => await _mediator.Send(new GetMyExpenseClaimsQuery(), cancellationToken);

    /// <summary>
    /// The signed-in employee submits a claim, with an optional receipt (PDF or image).
    /// </summary>
    [HttpPost("me")]
    [Authorize(Policy = PolicyNames.Expenses.Submit)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ApiResponse<ExpenseClaimDto>> Submit([FromForm] SubmitExpenseClaimForm form, CancellationToken cancellationToken)
    {
        UploadedFile? receipt = null;
        if (form.Receipt is { Length: > 0 } file)
        {
            receipt = new UploadedFile(file.OpenReadStream(), file.FileName, file.ContentType ?? string.Empty, file.Length);
        }

        try
        {
            return await _mediator.Send(new SubmitExpenseClaimCommand(
                form.Category, form.ExpenseDate, form.Amount, form.MerchantName, form.Description ?? string.Empty, receipt), cancellationToken);
        }
        finally
        {
            if (receipt != null)
            {
                await receipt.Content.DisposeAsync();
            }
        }
    }

    /// <summary>
    /// Downloads a claim's receipt. Open to the claimant and to anyone who can see the claim.
    /// </summary>
    [HttpGet("{id:int}/receipt")]
    [Authorize]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/pdf", "image/jpeg", "image/png")]
    public async Task<IActionResult> GetReceipt(int id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetExpenseReceiptQuery(id), cancellationToken);
        if (!result.IsSuccess || result.Data == null)
        {
            return Ok(result);
        }

        return File(result.Data.Content, result.Data.ContentType, result.Data.FileName);
    }

    /// <summary>
    /// The reporting manager approves a submitted claim.
    /// </summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = PolicyNames.Expenses.Approve)]
    public async Task<ApiResponse<ExpenseClaimDto>> ManagerApprove(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.ManagerApprove, null), cancellationToken);

    /// <summary>
    /// Finance approves a claim for reimbursement in the next payroll.
    /// </summary>
    [HttpPost("{id:int}/finance-approve")]
    [Authorize(Policy = PolicyNames.Expenses.Finance)]
    public async Task<ApiResponse<ExpenseClaimDto>> FinanceApprove(int id, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.FinanceApprove, null), cancellationToken);

    /// <summary>
    /// Rejects a claim with a reason. Allowed for the claimant's manager (submitted claims) and finance (unpaid claims).
    /// </summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = PolicyNames.Expenses.View)]
    public async Task<ApiResponse<ExpenseClaimDto>> Reject(int id, [FromBody] RejectExpenseRequest body, CancellationToken cancellationToken = default)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.Reject, body.Reason), cancellationToken);
}

/// <summary>
/// Multipart form for submitting an expense claim.
/// </summary>
public class SubmitExpenseClaimForm
{
    /// <summary>Expense category.</summary>
    public ExpenseCategory Category { get; set; }

    /// <summary>Date the expense was incurred.</summary>
    public DateOnly ExpenseDate { get; set; }

    /// <summary>Amount claimed.</summary>
    public decimal Amount { get; set; }

    /// <summary>Merchant or vendor, if any.</summary>
    public string? MerchantName { get; set; }

    /// <summary>What the expense was for.</summary>
    public string? Description { get; set; }

    /// <summary>Receipt file (PDF, JPG, PNG or WEBP).</summary>
    public IFormFile? Receipt { get; set; }
}
