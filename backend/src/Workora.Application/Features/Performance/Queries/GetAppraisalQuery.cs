using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Queries;

/// <summary>One review.</summary>
public record GetAppraisalQuery(int Id) : IRequest<ApiResponse<AppraisalDto>>;
