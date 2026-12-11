using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Payroll.DTOs;

/// <summary>A regular run that covers a month or a branch's month.</summary>
/// <param name="RunId">The run's id.</param>
/// <param name="Uuid">The run's public id.</param>
/// <param name="Status">The run's status.</param>
public sealed record PayrollCoverageRunDto(int RunId, Guid Uuid, PayrollStatus Status)
{
    /// <summary>Maps a run.</summary>
    /// <param name="run">The run.</param>
    /// <returns>The DTO.</returns>
    public static PayrollCoverageRunDto From(PayrollRun run) => new(run.Id, run.Uuid, run.Status);
}
