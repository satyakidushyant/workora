using MediatR;
using Workora.Application.Features.Shifts.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Shifts.Commands;

/// <summary>
/// Command to create a new shift definition.
/// </summary>
public record CreateShiftCommand(
    Guid CompanyId,
    string Name,
    string Code,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool SpansMidnight,
    int GracePeriodMinutes,
    int BreakMinutes,
    Guid? BranchId,
    string? Description,
    decimal? HalfDayHours = null,
    decimal? FullDayHours = null) : IRequest<ApiResponse<ShiftDto>>;
