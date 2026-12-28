using Workora.Domain.Enums;

namespace Workora.Application.Features.SalaryRevisions.DTOs;

/// <summary>A salary revision with what the caller may do with it.</summary>
public sealed record SalaryRevisionDto(
    Guid Id, Guid EmployeeId, string EmployeeCode, string EmployeeName, string? DepartmentName,
    SalaryRevisionKind Kind, decimal Value, decimal CurrentSalary, decimal NewSalary, decimal Change, decimal ChangePercent,
    string CurrentStructureName, string? NewStructureName, DateOnly EffectiveFrom, string Reason, SalaryRevisionStatus Status,
    string ProposedByName, DateTimeOffset ProposedAt, string? HrReviewedByName, DateTimeOffset? HrReviewedAt, string? HrNote,
    string? DecidedByName, DateTimeOffset? DecidedAt, string? DecisionNote,
    bool CanForward, bool CanApprove, bool CanReject, bool CanCancel, IReadOnlyList<SalaryArrearDto> Arrears, decimal ArrearsTotal);

/// <summary>What a revision adds to a month already paid at the old salary; <c>PayrollRunId</c> is the run that paid it.</summary>
public sealed record SalaryArrearDto(int PeriodYear, int PeriodMonth, string Month, decimal PaidDays, decimal PaidGross, decimal RevisedGross, decimal Amount,
    Guid? PayrollRunId);

/// <summary>The revisions the caller sees and what the caller may do.</summary>
public sealed record SalaryRevisionListDto(
    IReadOnlyList<SalaryRevisionDto> Items, bool CanSeeAll, bool CanReview, bool CanApprove, int WaitingForHr, int WaitingForFinance);

/// <summary>An employee the caller may propose a revision for, with the salary in force today.</summary>
public sealed record SalaryRevisionCandidateDto(
    Guid EmployeeId, string EmployeeCode, string Name, string? DepartmentName, decimal? CurrentSalary, Guid? StructureId, string? StructureName,
    bool HasOpenRevision);

/// <summary>A salary structure to move to.</summary>
public sealed record SalaryStructureOptionDto(Guid Id, string Name);

/// <summary>What the propose form needs.</summary>
public sealed record SalaryRevisionOptionsDto(
    IReadOnlyList<SalaryRevisionCandidateDto> Employees, IReadOnlyList<SalaryStructureOptionDto> Structures, DateOnly? EarliestDate,
    string? LastPaidMonth, DateOnly? ArrearsBefore);
