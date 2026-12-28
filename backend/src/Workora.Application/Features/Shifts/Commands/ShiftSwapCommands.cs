using MediatR;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Commands;

/// <summary>The signed-in employee asks a colleague to swap shifts on a day.</summary>
public sealed record RequestShiftSwapCommand(Guid ColleagueId, DateOnly SwapDate, string? Reason) : IRequest<ApiResponse<ShiftSwapDto>>;

/// <summary>The colleague accepts or declines.</summary>
public sealed record AnswerShiftSwapCommand(Guid Id, bool Accept, string? Note) : IRequest<ApiResponse<ShiftSwapDto>>;

/// <summary>HR approves a swap the colleague accepted; the roster changes for that day.</summary>
public sealed record ApproveShiftSwapCommand(Guid Id, string? Note) : IRequest<ApiResponse<ShiftSwapDto>>;

/// <summary>HR rejects an open swap.</summary>
public sealed record RejectShiftSwapCommand(Guid Id, string? Note) : IRequest<ApiResponse<ShiftSwapDto>>;

/// <summary>The employee who asked withdraws an open swap.</summary>
public sealed record CancelShiftSwapCommand(Guid Id) : IRequest<ApiResponse<ShiftSwapDto>>;

/// <summary>An optional note with an answer or a decision.</summary>
public sealed record ShiftSwapNoteRequest(string? Note);
