using Workora.Domain.Enums;

namespace Workora.Application.Features.CompanyMoves.DTOs;

/// <summary>A choice in a list.</summary>
public sealed record MoveChoiceDto(int Id, string Name);

/// <summary>A designation of a department.</summary>
public sealed record MoveDesignationDto(int Id, string Title, int DepartmentId);

/// <summary>A company the employee may move to, with what to place them in.</summary>
public sealed record MoveTargetDto(int CompanyId, string Name, string Code, string? LastPaidMonth, DateOnly EarliestDate,
    IReadOnlyList<MoveChoiceDto> Departments, IReadOnlyList<MoveDesignationDto> Designations, IReadOnlyList<MoveChoiceDto> Branches,
    IReadOnlyList<MoveChoiceDto> Managers, IReadOnlyList<MoveChoiceDto> Structures);

/// <summary>Whether and where the employee may move, and what stops it.</summary>
public sealed record CompanyMoveOptionsDto(int EmployeeId, string EmployeeName, string CompanyName, DateOnly HireDate,
    IReadOnlyList<string> Blockers, DateOnly LatestDate, IReadOnlyList<MoveTargetDto> Targets);

/// <summary>The record created in the new company.</summary>
public sealed record CompanyMoveResultDto(int PreviousEmployeeId, int EmployeeId, string EmployeeCode, int CompanyId, string CompanyName,
    DateOnly MoveDate);

/// <summary>One record of the person, in one company.</summary>
public sealed record EmployeeRecordDto(int EmployeeId, string EmployeeCode, int CompanyId, string CompanyName, DateOnly HireDate,
    DateOnly? LeftOn, EmploymentStatus Status, bool IsThis);
