using FluentValidation;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Expenses;

/// <summary>Lists claims: all of the company's for finance, the direct reports' for managers.</summary>
public record GetExpenseClaimsListQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<ExpenseClaimDto>>>
{
    /// <summary>Company (defaults to the active one).</summary>
    public int? CompanyId { get; init; }

    /// <summary>Optional status filter.</summary>
    public ExpenseStatus? Status { get; init; }

    /// <summary>Optional category filter.</summary>
    public ExpenseCategory? Category { get; init; }
}

/// <summary>Gets one claim.</summary>
public record GetExpenseClaimByIdQuery(int Id) : IRequest<ApiResponse<ExpenseClaimDto>>;

/// <summary>Gets the signed-in employee's claims.</summary>
public record GetMyExpenseClaimsQuery : IRequest<ApiResponse<IReadOnlyList<ExpenseClaimDto>>>;

/// <summary>Reads a claim's receipt (the claimant or someone who can see the claim). Null data when not allowed or missing.</summary>
public record GetExpenseReceiptQuery(int Id) : IRequest<ApiResponse<ReceiptFile>>;

/// <summary>The signed-in employee submits a claim, optionally with a receipt.</summary>
public record SubmitExpenseClaimCommand(
    ExpenseCategory Category,
    DateOnly ExpenseDate,
    decimal Amount,
    string? MerchantName,
    string Description,
    UploadedFile? Receipt) : IRequest<ApiResponse<ExpenseClaimDto>>;

/// <summary>What a reviewer does with a claim.</summary>
public enum ExpenseReviewAction
{
    /// <summary>The reporting manager approves.</summary>
    ManagerApprove = 1,

    /// <summary>Finance approves for payment.</summary>
    FinanceApprove = 2,

    /// <summary>Rejected with a reason.</summary>
    Reject = 3
}

/// <summary>A reviewer acts on a claim.</summary>
public record ReviewExpenseClaimCommand(int Id, ExpenseReviewAction Action, string? Reason) : IRequest<ApiResponse<ExpenseClaimDto>>;

/// <summary>Body of the reject endpoint.</summary>
public record RejectExpenseRequest(string Reason);

/// <summary>Limits on claims and receipts.</summary>
public static class ExpenseLimits
{
    /// <summary>Largest single claim.</summary>
    public const decimal MaxAmount = 500000m;

    /// <summary>Largest receipt file (5 MB).</summary>
    public const long MaxReceiptBytes = 5 * 1024 * 1024;

    /// <summary>Allowed receipt types by extension.</summary>
    public static readonly IReadOnlyDictionary<string, string> ReceiptTypes = new Dictionary<string, string>
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
    };
}

/// <summary>Validates <see cref="SubmitExpenseClaimCommand"/>.</summary>
public class SubmitExpenseClaimCommandValidator : AbstractValidator<SubmitExpenseClaimCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public SubmitExpenseClaimCommandValidator()
    {
        RuleFor(x => x.Category).IsInEnum().WithMessage("Choose a category.");
        RuleFor(x => x.ExpenseDate).NotEmpty().WithMessage("Enter the date of the expense.")
            .Must(d => d <= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5))).WithMessage("The date cannot be in the future.")
            .Must(d => d >= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-365))).WithMessage("Claims must be made within a year.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Enter the amount.")
            .LessThanOrEqualTo(ExpenseLimits.MaxAmount).WithMessage("A single claim can be at most 5,00,000.");
        RuleFor(x => x.MerchantName).MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().WithMessage("Say what it was for.").MaximumLength(500);
        When(x => x.Receipt != null, () =>
        {
            RuleFor(x => x.Receipt!.Length).GreaterThan(0).WithMessage("The receipt file is empty.")
                .LessThanOrEqualTo(ExpenseLimits.MaxReceiptBytes).WithMessage("The receipt can be at most 5 MB.")
                .OverridePropertyName("Receipt");
            RuleFor(x => x.Receipt!.FileName)
                .Must(n => ExpenseLimits.ReceiptTypes.ContainsKey(Path.GetExtension(n).ToLowerInvariant()))
                .WithMessage("Attach a PDF, JPG, PNG or WEBP file.")
                .OverridePropertyName("Receipt");
        });
    }
}

/// <summary>Validates <see cref="ReviewExpenseClaimCommand"/>.</summary>
public class ReviewExpenseClaimCommandValidator : AbstractValidator<ReviewExpenseClaimCommand>
{
    /// <summary>Initializes validation rules.</summary>
    public ReviewExpenseClaimCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.Reason).NotEmpty().When(x => x.Action == ExpenseReviewAction.Reject).WithMessage("Give a reason.");
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
