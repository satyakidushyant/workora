using Workora.Domain.Enums;

namespace Workora.Application.Features.Leave.DTOs;

/// <summary>A leave encashment request with what the caller may do with it.</summary>
public record LeaveEncashmentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string EmployeeCode,
    Guid LeaveTypeId,
    string LeaveTypeName,
    string LeaveTypeCode,
    int Year,
    decimal Days,
    string? Reason,
    LeaveEncashmentStatus Status,
    DateTimeOffset RequestedAt,
    string? DecidedByName,
    DateTimeOffset? DecidedAt,
    string? DecisionNote,
    Guid? PayrollRunId,
    decimal? PaidAmount,
    bool CanApprove,
    bool CanReject,
    bool CanCancel,
    string? YearName = null);

/// <summary>Encashment requests the caller sees; whether they decide them, may ask, and how many wait for them.</summary>
public record LeaveEncashmentListDto(IReadOnlyList<LeaveEncashmentDto> Items, bool CanManage, bool CanAsk, int WaitingForMe);

/// <summary>A leave type the caller may encash, and how much of it.</summary>
public record EncashableLeaveDto(
    Guid LeaveTypeId,
    string Name,
    string Code,
    decimal AvailableDays,
    decimal MinBalance,
    decimal MaxDaysPerYear,
    decimal UsedThisYear,
    decimal MaxNow,
    bool HasPending);

/// <summary>What the caller can encash this year and roughly what a day pays.</summary>
public record LeaveEncashmentOptionsDto(bool CanAsk, int Year, decimal? PerDay, IReadOnlyList<EncashableLeaveDto> Types, string? YearName = null);

/// <summary>Body of an HR decision.</summary>
public record LeaveEncashmentNoteRequest(string? Note);
