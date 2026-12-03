using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>An HR move on a review.</summary>
public record MoveAppraisalCommand(int Id, AppraisalMove Move) : IRequest<ApiResponse<AppraisalDto>>;
