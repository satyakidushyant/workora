using MediatR;
using Workora.Application.Features.Leave.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Leave.Queries;

/// <summary>Encashment requests: the company's for HR, the caller's own otherwise.</summary>
public record GetLeaveEncashmentsQuery(LeaveEncashmentStatus? Status) : IRequest<ApiResponse<LeaveEncashmentListDto>>;

/// <summary>The caller's leave types that can be encashed this year, with how many days they may encash now.</summary>
public record GetLeaveEncashmentOptionsQuery : IRequest<ApiResponse<LeaveEncashmentOptionsDto>>;
