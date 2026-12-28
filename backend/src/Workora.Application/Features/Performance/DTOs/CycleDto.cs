using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Performance.DTOs;

/// <summary>A review cycle.</summary>
public record CycleDto(Guid Id, string Name, DateOnly PeriodStart, DateOnly PeriodEnd, DateOnly DueDate, PerformanceCycleStatus Status,
    DateTimeOffset? ClosedAt, CycleCountsDto Counts)
{
    /// <summary>Maps a cycle.</summary>
    public static CycleDto From(PerformanceCycle c, CycleCounts counts) =>
        new(c.Uuid, c.Name, c.PeriodStart, c.PeriodEnd, c.DueDate, c.Status, c.ClosedAt, CycleCountsDto.From(counts));
}
