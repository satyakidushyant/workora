using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Changes who writes the manager review (none means HR).</summary>
public record ChangeReviewerCommand(int Id, int? ReviewerEmployeeId) : IRequest<ApiResponse<AppraisalDto>>;
