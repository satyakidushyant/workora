using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Expenses.Common;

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
