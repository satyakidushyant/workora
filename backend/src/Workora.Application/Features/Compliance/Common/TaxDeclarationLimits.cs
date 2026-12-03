using FluentValidation;
using MediatR;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>
/// Limits on declared amounts.
/// </summary>
public static class TaxDeclarationLimits
{
    /// <summary>Section 80C cap per year.</summary>
    public const decimal Section80C = 150000m;

    /// <summary>Section 80D cap per year (self, family and senior-citizen parents).</summary>
    public const decimal Section80D = 100000m;

    /// <summary>Interest on a self-occupied home loan, section 24(b).</summary>
    public const decimal HomeLoanInterest = 200000m;

    /// <summary>Upper bound for rent and other amounts, to catch typing mistakes.</summary>
    public const decimal Other = 10000000m;
}
