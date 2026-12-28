using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Recruitment.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Recruitment.Common;

/// <summary>Maps candidates with the uuid of the employee they were hired as (FR-AC.17); a candidate holds only the key.</summary>
public static class CandidateEmployees
{
    /// <summary>Maps candidates, reading the employees' uuids in one batch.</summary>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="candidates">The candidates, loaded with posting, interviews and offers.</param>
    /// <param name="actor">Who is asking.</param>
    /// <param name="now">The current time.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The DTOs, in the same order.</returns>
    public static async Task<IReadOnlyList<CandidateDto>> CandidateDtosAsync(this IEntityIdResolver ids, IReadOnlyList<Candidate> candidates,
        RecruitmentActor actor, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var employees = await ids.FindUuidsAsync<Employee>(candidates.Select(c => c.EmployeeId).OfType<int>().Distinct().ToList(), cancellationToken);
        return candidates.Select(c => CandidateDto.From(c, employees.Of(c.EmployeeId), actor, now)).ToList();
    }
}
