using MediatR;
using Workora.Application.Features.FieldTracking.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.FieldTracking.Queries;

/// <summary>The signed-in employee's field day (today when no date).</summary>
public sealed record GetMyFieldDayQuery(DateOnly? Date = null) : IRequest<ApiResponse<FieldDayDto>>;

/// <summary>One person's field day (today when no date); the person may be in any company the caller may use.</summary>
public sealed record GetFieldDayQuery(Guid EmployeeId, DateOnly? Date = null) : IRequest<ApiResponse<FieldDayDto>>;

/// <summary>
/// Everyone the caller may see who worked in the field on a day (today when no date): in the active company, or with
/// <paramref name="AllCompanies"/> in every company the caller may use (FR-27.4).
/// </summary>
/// <param name="Date">The day.</param>
/// <param name="AllCompanies">True for every company the caller may use.</param>
public sealed record GetFieldBoardQuery(DateOnly? Date = null, bool AllCompanies = false) : IRequest<ApiResponse<FieldBoardDto>>;

/// <summary>Visits checked in between two dates, newest first.</summary>
public sealed record GetFieldVisitsQuery(DateOnly From, DateOnly To, Guid? EmployeeId = null, string? SearchTerm = null, int PageNumber = 1,
    int PageSize = 20) : IRequest<ApiResponse<FieldVisitPageDto>>;

/// <summary>Opens a visit's signature or photo, when the caller may see the visit.</summary>
public sealed record GetFieldVisitFileQuery(Guid VisitId, Guid FileId) : IRequest<ApiResponse<FieldVisitFileContent>>;
