using MediatR;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Queries;

/// <summary>The swaps the caller sees: HR every one of the company, others those they asked or were asked.</summary>
public sealed record GetShiftSwapsQuery(ShiftSwapStatus? Status = null) : IRequest<ApiResponse<ShiftSwapListDto>>;

/// <summary>The caller's shift on a day and the colleagues they could swap with.</summary>
public sealed record GetShiftSwapOptionsQuery(DateOnly Date) : IRequest<ApiResponse<ShiftSwapOptionsDto>>;
