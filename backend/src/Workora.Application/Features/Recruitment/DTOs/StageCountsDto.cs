using Workora.Domain.Enums;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>Candidates of a posting per stage.</summary>
public record StageCountsDto(int Applied, int Screening, int Interview, int Offered, int Hired, int Rejected, int Withdrawn)
{
    /// <summary>Still in the running.</summary>
    public int Active => Applied + Screening + Interview + Offered;

    /// <summary>Everyone ever added.</summary>
    public int Total => Active + Hired + Rejected + Withdrawn;

    /// <summary>Builds the counts from a stage map.</summary>
    public static StageCountsDto From(IReadOnlyDictionary<CandidateStage, int>? counts)
    {
        int Of(CandidateStage s) => counts != null && counts.TryGetValue(s, out var n) ? n : 0;
        return new(Of(CandidateStage.Applied), Of(CandidateStage.Screening), Of(CandidateStage.Interview), Of(CandidateStage.Offered),
            Of(CandidateStage.Hired), Of(CandidateStage.Rejected), Of(CandidateStage.Withdrawn));
    }
}
