using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>An HR move on a review.</summary>
public record MoveAppraisalCommand(Guid Id, AppraisalMove Move) : IRequest<ApiResponse<AppraisalDto>>;
