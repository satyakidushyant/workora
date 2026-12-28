using Workora.Application.Common.Models;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.FieldTracking.DTOs;

/// <summary>A travel-allowance expense claim and where it is.</summary>
public sealed record TravelClaimDto(Guid Id, ExpenseStatus Status, decimal Amount, decimal Km, decimal RatePerKm, string? RejectionReason)
{
    /// <summary>Maps a claim, or null.</summary>
    public static TravelClaimDto? From(ExpenseClaim? c) =>
        c == null ? null : new(c.Uuid, c.Status, c.Amount, c.TravelKm ?? 0m, c.TravelRatePerKm ?? 0m, c.RejectionReason);
}

/// <summary>One person's month: visits, km, the allowance at the rate, and their claim.</summary>
public sealed record TravelAllowanceRowDto(Guid EmployeeId, string EmployeeCode, string EmployeeName, int Visits, decimal Km, decimal Amount,
    TravelClaimDto? Claim);

/// <summary>A month's travel allowance for everyone the reader may see (FR-27.3).</summary>
public sealed record TravelAllowanceReportDto(int Year, int Month, decimal RatePerKm, IReadOnlyList<TravelAllowanceRowDto> Rows, decimal TotalKm,
    decimal TotalAmount);

/// <summary>The signed-in employee's month and whether they can claim it.</summary>
public sealed record MyTravelAllowanceDto(int Year, int Month, decimal RatePerKm, int Visits, decimal Km, decimal Amount, TravelClaimDto? Claim,
    bool CanClaim, string? WhyNot);

/// <summary>The report as an Excel download.</summary>
public sealed record TravelAllowanceFile(Stream Content, string FileName, string ContentType) : IFileContent;
