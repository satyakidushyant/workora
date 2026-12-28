namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>A level of the company's payroll approval chain.</summary>
public sealed record PayrollApprovalLevelDto(int Level, string Name, Guid RoleId, string RoleName);

/// <summary>A role that may sign a level (it grants <c>payroll.approve</c>).</summary>
public sealed record PayrollApproverRoleDto(Guid Id, string Name);

/// <summary>The active company's approval chain and the roles a level may use.</summary>
public sealed record PayrollApprovalSetupDto(IReadOnlyList<PayrollApprovalLevelDto> Levels, IReadOnlyList<PayrollApproverRoleDto> Roles);

/// <summary>Why a run is sent back.</summary>
public sealed record PayrollSendBackRequestDto(string Reason);

/// <summary>A level to save.</summary>
public sealed record PayrollApprovalLevelInput(string Name, Guid RoleId);

/// <summary>Where a run stands at one level: signed (with who and when), waiting next, or later.</summary>
public sealed record PayrollApprovalStepDto(int Level, string Name, string RoleName, string Status, string? SignedBy, DateTimeOffset? SignedAt);

/// <summary>A step taken on a run: <c>Approved</c> (a level signed) or <c>SentBack</c> with the reason.</summary>
public sealed record PayrollApprovalHistoryDto(string Action, int Level, string LevelName, string By, DateTimeOffset At, string? Comment);

/// <summary>
/// A run's approval: the steps of the chain (empty when the company has none), the level waiting, whether the caller may sign it or send
/// the run back and why not, and everything done on the run, newest first.
/// </summary>
public sealed record PayrollRunApprovalsDto(IReadOnlyList<PayrollApprovalStepDto> Steps, string? Waiting, bool CanApprove, bool CanSendBack,
    string? CannotApproveReason, IReadOnlyList<PayrollApprovalHistoryDto> History);
