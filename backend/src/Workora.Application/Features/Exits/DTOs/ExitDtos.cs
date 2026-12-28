using Workora.Domain.Enums;

namespace Workora.Application.Features.Exits.DTOs;

/// <summary>One clearance step and whether the caller may tick it.</summary>
public sealed record ExitItemDto(Guid Id, ExitClearanceArea Area, string Title, bool IsDone, string? DoneByName, DateTimeOffset? DoneAt, string? Note,
    bool CanTick);

/// <summary>An asset the employee still holds.</summary>
public sealed record ExitAssetDto(Guid AssetId, string Name, string AssetTag, string Category, DateOnly AssignedDate);

/// <summary>An exit with its clearance, the assets still out and what the caller may do.</summary>
public sealed record ExitDto(
    Guid Id, Guid EmployeeId, string EmployeeCode, string EmployeeName, string? DepartmentName, ExitType Type, ExitStatus Status,
    DateOnly RequestedLastDay, DateOnly LastWorkingDay, string Reason, string SubmittedByName, DateTimeOffset SubmittedAt,
    string? AcceptedByName, DateTimeOffset? AcceptedAt, string? HrNote, string? ClosedByName, DateTimeOffset? ClosedAt,
    IReadOnlyList<ExitItemDto> Items, int StepsDone, IReadOnlyList<ExitAssetDto> AssetsOut,
    bool CanAccept, bool CanWithdraw, bool CanComplete, string? CompleteBlockedBy);

/// <summary>The company's exits and what the caller may do.</summary>
public sealed record ExitListDto(IReadOnlyList<ExitDto> Items, bool CanManage, int Submitted, int InClearance);

/// <summary>An employee HR may start an exit for.</summary>
public sealed record ExitCandidateDto(Guid EmployeeId, string EmployeeCode, string Name, string? DepartmentName, bool HasOpenExit);

/// <summary>The signed-in employee's latest exit, and whether they may resign now.</summary>
public sealed record MyExitDto(ExitDto? Exit, bool CanResign, bool CanWithdraw);
