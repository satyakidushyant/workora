using Workora.Domain.Enums;

namespace Workora.Application.Features.Loans.DTOs;

/// <summary>Body of the settle endpoint.</summary>
/// <param name="Kind">Paid off in one go or written off.</param>
/// <param name="SettledOn">The day it was settled.</param>
/// <param name="Note">How it was settled.</param>
public record SettleLoanRequest(LoanClosureKind Kind, DateOnly SettledOn, string Note);
