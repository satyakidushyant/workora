using MediatR;
using Workora.Application.Features.Holidays.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Holidays.Commands;

/// <summary>
/// Adds a weekly-off policy to the active company and assigns it to branches (taking them from any other policy).
/// </summary>
public record CreateWeeklyOffPolicyCommand(
    string Name,
    IReadOnlyList<DayOfWeek> Days,
    bool AlternateSaturdays,
    IReadOnlyList<Guid> BranchIds) : IRequest<ApiResponse<WeeklyOffPolicyDto>>;

/// <summary>
/// Changes a weekly-off policy and the branches it covers; branches left out go back to the company's weekly days off.
/// </summary>
public record UpdateWeeklyOffPolicyCommand(
    Guid Id,
    string Name,
    IReadOnlyList<DayOfWeek> Days,
    bool AlternateSaturdays,
    IReadOnlyList<Guid> BranchIds) : IRequest<ApiResponse<WeeklyOffPolicyDto>>;

/// <summary>
/// Removes a weekly-off policy; its branches go back to the company's weekly days off.
/// </summary>
public record DeleteWeeklyOffPolicyCommand(Guid Id) : IRequest<ApiResponse<bool>>;
