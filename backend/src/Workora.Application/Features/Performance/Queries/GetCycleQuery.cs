using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Queries;

/// <summary>A cycle with its reviews.</summary>
public record GetCycleQuery(int Id) : IRequest<ApiResponse<CycleDetailDto>>;
