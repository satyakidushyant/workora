using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// An entry on a candidate's timeline: a recruiter's note or a line recording what happened.
/// </summary>
public class CandidateNote : TenantAuditableEntity
{
    /// <summary>
    /// Foreign key identifier for the candidate.
    /// </summary>
    public int CandidateId { get; private set; }

    /// <summary>
    /// Note or activity.
    /// </summary>
    public CandidateNoteKind Kind { get; private set; }

    /// <summary>
    /// The user who wrote it; empty when the candidate acted through their offer link.
    /// </summary>
    public int? AuthorUserId { get; private set; }

    /// <summary>
    /// Name shown with the entry.
    /// </summary>
    public string AuthorName { get; private set; } = string.Empty;

    /// <summary>
    /// The text.
    /// </summary>
    public string Body { get; private set; } = null!;

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private CandidateNote() { }

    /// <summary>
    /// Creates an entry; use <see cref="Candidate.AddNote"/>.
    /// </summary>
    internal static CandidateNote Create(int candidateId, CandidateNoteKind kind, int? authorUserId, string authorName, string body)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException(RecruitmentMessages.NoteIsRequired);
        return new CandidateNote
        {
            CandidateId = candidateId,
            Kind = kind,
            AuthorUserId = authorUserId,
            AuthorName = authorName.Trim(),
            Body = body.Trim(),
            IsActive = true
        };
    }
}
