using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Overtime;

/// <summary>An overtime request, with what the caller may do with it.</summary>
public record OvertimeRequestDto(
    int Id,
    int EmployeeId,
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
        o.Id,
        o.EmployeeId,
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

/// <summary>A page of requests with the total hours of everything matching the filter.</summary>
public record OvertimePageDto(IReadOnlyList<OvertimeRequestDto> Items, int TotalCount, int PageNumber, int PageSize, decimal TotalHours);
