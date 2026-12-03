using Workora.Domain.Interfaces;

namespace Workora.Application.Features.Performance.DTOs;

/// <summary>Reviews by status in a cycle.</summary>
public record CycleCountsDto(int Total, int SelfReview, int ManagerReview, int ReadyToFinalize, int Finalized)
{
    /// <summary>Maps counts.</summary>
    public static CycleCountsDto From(CycleCounts c) => new(c.Total, c.SelfReview, c.ManagerReview, c.ReadyToFinalize, c.Finalized);
}
