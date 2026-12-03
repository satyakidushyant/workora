using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Queries;

// ---------------------------------------------------------------- cycles

/// <summary>Cycles of the active company.</summary>
public record GetCyclesQuery(int? CompanyId = null) : IRequest<ApiResponse<IReadOnlyList<CycleDto>>>;
