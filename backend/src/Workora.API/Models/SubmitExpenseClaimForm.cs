using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Workora.Domain.Enums;

namespace Workora.API.Models;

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
