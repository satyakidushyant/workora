using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Loans.DTOs;

/// <summary>
/// A loan, with its schedule when loaded.
/// </summary>
public record LoanDto(
    Guid Id,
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
    /// <summary>Maps loans with their schedules.</summary>
    public static async Task<IReadOnlyList<LoanDto>> WithSchedulesAsync(IReadOnlyCollection<LoanRecord> loans, IEntityIdResolver ids, CancellationToken cancellationToken)
    {
        var runs = await ids.FindRunUuidsAsync(loans.SelectMany(l => l.EmiSchedules).Select(e => e.PayrollRunId), cancellationToken);
        return loans.Select(l => Map(l, true, runs)).ToList();
    }

    /// <summary>Maps a loan with its schedule.</summary>
    public static async Task<LoanDto> WithScheduleAsync(LoanRecord loan, IEntityIdResolver ids, CancellationToken cancellationToken) =>
        (await WithSchedulesAsync([loan], ids, cancellationToken))[0];

    /// <summary>Maps a loan without its schedule.</summary>
    public static LoanDto Summary(LoanRecord loan) => Map(loan, false, new Dictionary<int, Guid>());

    private static LoanDto Map(LoanRecord l, bool withSchedule, IReadOnlyDictionary<int, Guid> runs)
    {
        var schedule = l.EmiSchedules.OrderBy(e => e.InstallmentNumber).ToList();
        var next = l.Status == LoanStatus.Active ? schedule.FirstOrDefault(e => !e.IsPaid && e.SettledOn == null) : null;
        return new LoanDto(
            l.Uuid,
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
                ? schedule.Select(e => new LoanInstalmentDto(e.InstallmentNumber, e.DueDate, e.EmiAmount, e.IsPaid, e.PaidAt, runs.PaidBy(e.PayrollRunId), e.SettledOn)).ToList()
                : Array.Empty<LoanInstalmentDto>());
    }
}
