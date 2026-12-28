using Workora.Application.Features.Recruitment.Common;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Recruitment.DTOs;

/// <summary>
/// A candidate with interview rounds, offers and timeline. Interviewers get only their own rounds, and no offers or timeline.
/// </summary>
public record CandidateDetailDto(CandidateDto Candidate, IReadOnlyList<InterviewDto> Interviews, IReadOnlyList<OfferDto> Offers, IReadOnlyList<CandidateNoteDto> Notes)
{
    /// <summary>Maps a fully loaded candidate.</summary>
    /// <param name="c">The candidate.</param>
    /// <param name="employeeId">The uuid of the employee they were hired as, if any.</param>
    /// <param name="actor">Who is asking.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The DTO.</returns>
    public static CandidateDetailDto From(Candidate c, Guid? employeeId, RecruitmentActor actor, DateTimeOffset now) => new(
        CandidateDto.From(c, employeeId, actor, now),
        c.Interviews.Where(actor.CanSee).OrderBy(i => i.Round).ThenBy(i => i.Id).Select(i => InterviewDto.From(i, actor)).ToList(),
        actor.SeesOffers ? c.Offers.OrderByDescending(o => o.Id).Select(o => OfferDto.From(o, c, actor, now)).ToList() : new List<OfferDto>(),
        actor.SeesPipeline
            ? c.Notes.OrderBy(n => n.CreatedAt).ThenBy(n => n.Id).Select(n => new CandidateNoteDto(n.Uuid, n.Kind, n.AuthorName, n.Body, n.CreatedAt)).ToList()
            : new List<CandidateNoteDto>());
}
