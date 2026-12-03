using FluentValidation;
using MediatR;
using Workora.Application.Features.Overtime.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Overtime.Queries;

/// <summary>The signed-in employee's requests.</summary>
public record GetMyOvertimeQuery : IRequest<ApiResponse<IReadOnlyList<OvertimeRequestDto>>>;
