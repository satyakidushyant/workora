using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Loans.DTOs;

/// <summary>
/// A loan, with its schedule when loaded.
/// </summary>
public record LoanDto(
    int Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    LoanType LoanType,
    decimal PrincipalAmount,
    int TenureMonths,
    decimal MonthlyEmi,
    decimal TotalRepaid,
    decimal RemainingBalance,
    DateOnly DisbursementDate,
    LoanStatus Status,
    string Reason,
    string? RejectionReason,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset CreatedAt,
    int PaidInstalments,
    DateOnly? NextDueDate,
    decimal? NextDueAmount,
    decimal SettledAmount,
    LoanClosureKind? ClosureKind,
    DateOnly? ClosedOn,
    string? ClosureNote,
    DateTimeOffset? HrReviewedAt,
    string? HrNote,
    IReadOnlyList<LoanInstalmentDto> Schedule)
{
    /// <summary>Maps a loan; the schedule is included when <paramref name="withSchedule"/> is true.</summary>
    public static LoanDto From(LoanRecord l, bool withSchedule)
    {
        var schedule = l.EmiSchedules.OrderBy(e => e.InstallmentNumber).ToList();
        var next = l.Status == LoanStatus.Active ? schedule.FirstOrDefault(e => !e.IsPaid && e.SettledOn == null) : null;
        return new LoanDto(
            l.Id,
            l.Employee?.Uuid ?? Guid.Empty,
            l.Employee?.EmployeeCode ?? string.Empty,
            l.Employee != null ? $"{l.Employee.FirstName} {l.Employee.LastName}".Trim() : string.Empty,
            l.LoanType,
            l.PrincipalAmount,
            l.TenureMonths,
            l.MonthlyEmi,
            l.TotalRepaid,
            l.RemainingBalance,
            l.DisbursementDate,
            l.Status,
            l.Reason,
            l.RejectionReason,
            l.ApprovedAt,
            l.CreatedAt,
            schedule.Count(e => e.IsPaid),
            next?.DueDate,
            next?.EmiAmount,
            l.SettledAmount,
            l.ClosureKind,
            l.ClosedOn,
            l.ClosureNote,
            l.HrReviewedAt,
            l.HrNote,
            withSchedule
                ? schedule.Select(e => new LoanInstalmentDto(e.InstallmentNumber, e.DueDate, e.EmiAmount, e.IsPaid, e.PaidAt, e.PayrollRunId, e.SettledOn)).ToList()
                : Array.Empty<LoanInstalmentDto>());
    }
}
