using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Changes an open cycle.</summary>
public record UpdateCycleCommand : CycleFields, IRequest<ApiResponse<CycleDetailDto>>
{
    /// <summary>Cycle.</summary>
    public int Id { get; init; }
}
