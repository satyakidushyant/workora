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
    [Authorize(Policy = "expenses.view")]
    public async Task<ApiResponse<PagedResponse<ExpenseClaimDto>>> GetClaims([FromQuery] GetExpenseClaimsListQuery query)
        => await _mediator.Send(query);

    /// <summary>
    /// Gets a claim the caller may see.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "expenses.view")]
    public async Task<ApiResponse<ExpenseClaimDto>> GetClaim(int id)
        => await _mediator.Send(new GetExpenseClaimByIdQuery(id));

    /// <summary>
    /// Lists the signed-in employee's claims.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = "expenses.submit")]
    public async Task<ApiResponse<IReadOnlyList<ExpenseClaimDto>>> GetMyClaims()
        => await _mediator.Send(new GetMyExpenseClaimsQuery());

    /// <summary>
    /// The signed-in employee submits a claim, with an optional receipt (PDF or image).
    /// </summary>
    [HttpPost("me")]
    [Authorize(Policy = "expenses.submit")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ApiResponse<ExpenseClaimDto>> Submit([FromForm] SubmitExpenseClaimForm form, CancellationToken ct)
    {
        UploadedFile? receipt = null;
        if (form.Receipt is { Length: > 0 } file)
        {
            receipt = new UploadedFile(file.OpenReadStream(), file.FileName, file.ContentType ?? string.Empty, file.Length);
        }

        try
        {
            return await _mediator.Send(new SubmitExpenseClaimCommand(
                form.Category, form.ExpenseDate, form.Amount, form.MerchantName, form.Description ?? string.Empty, receipt), ct);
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
    public async Task<IActionResult> GetReceipt(int id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetExpenseReceiptQuery(id), ct);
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
    [Authorize(Policy = "expenses.approve")]
    public async Task<ApiResponse<ExpenseClaimDto>> ManagerApprove(int id)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.ManagerApprove, null));

    /// <summary>
    /// Finance approves a claim for reimbursement in the next payroll.
    /// </summary>
    [HttpPost("{id:int}/finance-approve")]
    [Authorize(Policy = "expenses.finance")]
    public async Task<ApiResponse<ExpenseClaimDto>> FinanceApprove(int id)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.FinanceApprove, null));

    /// <summary>
    /// Rejects a claim with a reason. Allowed for the claimant's manager (submitted claims) and finance (unpaid claims).
    /// </summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = "expenses.view")]
    public async Task<ApiResponse<ExpenseClaimDto>> Reject(int id, [FromBody] RejectExpenseRequest body)
        => await _mediator.Send(new ReviewExpenseClaimCommand(id, ExpenseReviewAction.Reject, body.Reason));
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
