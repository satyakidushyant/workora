using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Domain.Enums;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Writes a rating with comments.</summary>
public record RateAppraisalCommand(Guid Id, AppraisalStep Step, int Rating, string? Comments) : IRequest<ApiResponse<AppraisalDto>>;
