using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.Common;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Writes a rating with comments.</summary>
public record RateAppraisalCommand(int Id, AppraisalStep Step, int Rating, string? Comments) : IRequest<ApiResponse<AppraisalDto>>;
