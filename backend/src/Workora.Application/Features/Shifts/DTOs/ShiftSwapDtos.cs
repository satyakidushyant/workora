using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Shifts.DTOs;

/// <summary>A shift as shown on a swap.</summary>
public sealed record ShiftSlotDto(Guid ShiftId, string Name, string Code, TimeOnly StartTime, TimeOnly EndTime)
{
    /// <summary>Maps a shift.</summary>
    public static ShiftSlotDto From(Shift s) => new(s.Uuid, s.Name, s.Code, s.StartTime, s.EndTime);
}

/// <summary>A swap request and what the caller may do with it.</summary>
public sealed record ShiftSwapDto(
    Guid Id,
    Guid RequesterId,
    string RequesterName,
    string RequesterCode,
    Guid ColleagueId,
    string ColleagueName,
    string ColleagueCode,
    DateOnly SwapDate,
    ShiftSlotDto RequesterShift,
    ShiftSlotDto ColleagueShift,
    string Reason,
    ShiftSwapStatus Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ColleagueAnsweredAt,
    string? ColleagueNote,
    string? DecidedByName,
    DateTimeOffset? DecidedAt,
    string? DecisionNote,
    bool CanAnswer,
    bool CanApprove,
    bool CanReject,
    bool CanCancel);

/// <summary>The swaps the caller sees, whether they are HR, and how many wait for them.</summary>
public sealed record ShiftSwapListDto(IReadOnlyList<ShiftSwapDto> Items, bool CanManage, bool CanAsk, int WaitingForMe);

/// <summary>A colleague who works another shift that day.</summary>
public sealed record SwapColleagueDto(Guid EmployeeId, string Name, string EmployeeCode, string? Department, ShiftSlotDto Shift);

/// <summary>What the request form needs for a day.</summary>
public sealed record ShiftSwapOptionsDto(DateOnly Date, DateOnly EarliestDate, DateOnly LatestDate, bool CanAsk, ShiftSlotDto? MyShift,
    IReadOnlyList<SwapColleagueDto> Colleagues);
