using AutoMapper;
using MediatR;
using Workora.Application.Common.Models;
using Workora.Application.Features.Attendance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Attendance.Queries;

/// <summary>
/// The signed-in employee's own correction requests, newest first.
/// </summary>
public record GetMyCorrectionsQuery : PagedQueryBase, IRequest<ApiResponse<PagedResponse<AttendanceCorrectionDto>>>
{
    /// <summary>
    /// Optional status filter.
    /// </summary>
    public CorrectionStatus? Status { get; init; }
}
