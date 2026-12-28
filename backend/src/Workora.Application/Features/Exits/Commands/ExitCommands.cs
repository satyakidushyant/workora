using MediatR;
using Workora.Application.Features.Exits.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Exits.Commands;

/// <summary>The signed-in employee resigns, asking for a last working day.</summary>
public sealed record ResignCommand(DateOnly LastWorkingDay, string? Reason) : IRequest<ApiResponse<MyExitDto>>;

/// <summary>The signed-in employee withdraws their resignation before HR accepts it.</summary>
public sealed record WithdrawMyResignationCommand : IRequest<ApiResponse<MyExitDto>>;

/// <summary>HR starts an exit: a resignation received another way, or a termination. It goes straight to clearance.</summary>
public sealed record StartExitCommand(Guid EmployeeId, ExitType Type, DateOnly LastWorkingDay, string? Reason) : IRequest<ApiResponse<ExitDto>>;

/// <summary>HR accepts a resignation with the agreed last working day.</summary>
public sealed record AcceptExitCommand(Guid Id, DateOnly LastWorkingDay, string? Note) : IRequest<ApiResponse<ExitDto>>;

/// <summary>HR withdraws an exit; the employee stays.</summary>
public sealed record WithdrawExitCommand(Guid Id, string? Note) : IRequest<ApiResponse<ExitDto>>;

/// <summary>Ticks or unticks a clearance step.</summary>
public sealed record MarkExitItemCommand(Guid Id, Guid ItemId, bool Done, string? Note) : IRequest<ApiResponse<ExitDto>>;

/// <summary>HR completes the exit: the employment ends on the last working day.</summary>
public sealed record CompleteExitCommand(Guid Id) : IRequest<ApiResponse<ExitDto>>;

/// <summary>The body of <c>POST /exits/{id}/accept</c>.</summary>
public sealed record AcceptExitRequest(DateOnly LastWorkingDay, string? Note);

/// <summary>The body of <c>POST /exits/{id}/withdraw</c>.</summary>
public sealed record WithdrawExitRequest(string? Note);

/// <summary>The body of <c>PATCH /exits/{id}/items/{itemId}</c>.</summary>
public sealed record MarkExitItemRequest(bool Done, string? Note);
