using FluentValidation;
using MediatR;
using Workora.Application.Features.Performance.DTOs;
using Workora.Shared.Responses;

namespace Workora.Application.Features.Performance.Commands;

/// <summary>Adds employees to a cycle: everyone current, or the ones listed.</summary>
public record AddParticipantsCommand : IRequest<ApiResponse<CycleDetailDto>>
{
    /// <summary>Cycle.</summary>
    public int Id { get; init; }

    /// <summary>Every current employee who joined by the end of the period.</summary>
    public bool Everyone { get; init; }

    /// <summary>Chosen employees (when not everyone).</summary>
    public List<int> EmployeeIds { get; init; } = new();
}
