using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Overtime.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Overtime.DTOs;

/// <summary>An overtime request, with what the caller may do with it.</summary>
public record OvertimeRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    DateOnly OvertimeDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal Hours,
    string Reason,
    OvertimeRequestStatus Status,
    DateTimeOffset? ReviewedAt,
    string? ReviewComments,
    Guid? PayrollRunId,
    decimal? PaidAmount,
    DateTimeOffset CreatedAt,
    bool CanReview,
    bool CanCancel)
{
    /// <summary>Maps requests; <paramref name="reviewer"/> null for the employee's own view.</summary>
    public static async Task<IReadOnlyList<OvertimeRequestDto>> FromAsync(IReadOnlyCollection<OvertimeRequest> requests, OvertimeReviewer? reviewer, IEntityIdResolver ids,
        CancellationToken cancellationToken, bool own = false)
    {
        var runs = await ids.FindRunUuidsAsync(requests.Select(o => o.PayrollRunId), cancellationToken);
        return requests.Select(o => Map(o, reviewer, own, runs)).ToList();
    }

    /// <summary>Maps a request; <paramref name="reviewer"/> null for the employee's own view.</summary>
    public static async Task<OvertimeRequestDto> FromAsync(OvertimeRequest request, OvertimeReviewer? reviewer, IEntityIdResolver ids,
        CancellationToken cancellationToken, bool own = false) =>
        (await FromAsync([request], reviewer, ids, cancellationToken, own))[0];

    private static OvertimeRequestDto Map(OvertimeRequest o, OvertimeReviewer? reviewer, bool own, IReadOnlyDictionary<int, Guid> runs) => new(
        o.Uuid,
        o.Employee?.Uuid ?? Guid.Empty,
        o.Employee?.EmployeeCode ?? string.Empty,
        o.Employee != null ? $"{o.Employee.FirstName} {o.Employee.LastName}".Trim() : string.Empty,
        o.OvertimeDate,
        o.StartTime,
        o.EndTime,
        o.HoursRequested,
        o.Reason,
        o.IsPending ? OvertimeRequestStatus.PendingManagerApproval : o.Status,
        o.ReviewedAt,
        o.ReviewComments,
        runs.PaidBy(o.PayrollRunId),
        o.PaidAmount,
        o.CreatedAt,
        reviewer?.CanReview(o) ?? false,
        own && o.IsPending);
}
