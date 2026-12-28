using Workora.Domain.Enums;

namespace Workora.Application.Features.CompanyMoves.DTOs;

/// <summary>A choice in a list (a manager or salary structure, known by its number).</summary>
public sealed record MoveChoiceDto(int Id, string Name);

/// <summary>A department or branch to choose, known by its uuid (FR-AC.17).</summary>
public sealed record MoveRefDto(Guid Id, string Name);

/// <summary>A designation of a department; both are uuids.</summary>
public sealed record MoveDesignationDto(Guid Id, string Title, Guid DepartmentId);

/// <summary>A company the employee may move to (by its uuid), with what to place them in.</summary>
public sealed record MoveTargetDto(Guid CompanyId, string Name, string Code, string? LastPaidMonth, DateOnly EarliestDate,
    IReadOnlyList<MoveRefDto> Departments, IReadOnlyList<MoveDesignationDto> Designations, IReadOnlyList<MoveRefDto> Branches,
    IReadOnlyList<MoveRefDto> Managers, IReadOnlyList<MoveChoiceDto> Structures);

/// <summary>Whether and where the employee may move, and what stops it.</summary>
public sealed record CompanyMoveOptionsDto(Guid EmployeeId, string EmployeeName, string CompanyName, DateOnly HireDate,
    IReadOnlyList<string> Blockers, DateOnly LatestDate, IReadOnlyList<MoveTargetDto> Targets);

/// <summary>The record created in the new company.</summary>
public sealed record CompanyMoveResultDto(Guid PreviousEmployeeId, Guid EmployeeId, string EmployeeCode, Guid CompanyId, string CompanyName,
    DateOnly MoveDate);

/// <summary>One record of the person, in one company.</summary>
public sealed record EmployeeRecordDto(Guid EmployeeId, string EmployeeCode, Guid CompanyId, string CompanyName, DateOnly HireDate,
    DateOnly? LeftOn, EmploymentStatus Status, bool IsThis);
