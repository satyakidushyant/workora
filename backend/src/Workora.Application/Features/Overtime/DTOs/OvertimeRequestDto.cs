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
    int? PayrollRunId,
    decimal? PaidAmount,
    DateTimeOffset CreatedAt,
    bool CanReview,
    bool CanCancel)
{
    /// <summary>Maps a request; <paramref name="reviewer"/> null for the employee's own view.</summary>
    public static OvertimeRequestDto From(OvertimeRequest o, OvertimeReviewer? reviewer, bool own = false) => new(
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
        o.PayrollRunId,
        o.PaidAmount,
        o.CreatedAt,
        reviewer?.CanReview(o) ?? false,
        own && o.IsPending);
}
