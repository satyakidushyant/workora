using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Domain.Exceptions;
using Workora.Domain.ValueObjects;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// An offer of employment to a candidate.
/// Draft → Sent (a link the candidate opens without signing in, valid for a set time) → Accepted or Declined;
/// the company can withdraw a draft or sent offer, and send a sent one again with a new link.
/// Only a hash of the link's token is stored.
/// </summary>
public class JobOffer : TenantAuditableEntity
{
    /// <summary>Row version (PostgreSQL <c>xmin</c>); an offer is answered or withdrawn once (NFR-CONC.1).</summary>
    public uint Version { get; private set; }

    /// <summary>What the letter said when it was sent; null while the offer is a draft.</summary>
    public OfferLetterTerms? Letter { get; private set; }

    /// <summary>
    /// Foreign key identifier for the candidate.
    /// </summary>
    public int CandidateId { get; private set; }

    /// <summary>
    /// Navigation property to the candidate.
    /// </summary>
    public Candidate Candidate { get; private set; } = null!;

    /// <summary>
    /// The designation offered.
    /// </summary>
    public int? DesignationId { get; private set; }

    /// <summary>
    /// Navigation property to the designation.
    /// </summary>
    public Designation? Designation { get; private set; }

    /// <summary>
    /// Yearly compensation (CTC) offered.
    /// </summary>
    public decimal OfferedSalary { get; private set; }

    /// <summary>
    /// Expected first working day.
    /// </summary>
    public DateOnly JoiningDate { get; private set; }

    /// <summary>
    /// Status as stored (never <see cref="OfferStatus.Expired"/>; see <see cref="StatusAt"/>).
    /// </summary>
    public OfferStatus Status { get; private set; } = OfferStatus.Draft;

    /// <summary>
    /// SHA-256 hash of the current link's token.
    /// </summary>
    public string? TokenHash { get; private set; }

    /// <summary>
    /// When the current link stops working.
    /// </summary>
    public DateTimeOffset? LinkExpiresAt { get; private set; }

    /// <summary>
    /// When the offer was last sent.
    /// </summary>
    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>
    /// When the candidate answered, or the company withdrew it.
    /// </summary>
    public DateTimeOffset? RespondedAt { get; private set; }

    /// <summary>
    /// Why the candidate declined.
    /// </summary>
    public string? DeclineReason { get; private set; }

    /// <summary>
    /// Terms or remarks shown on the letter.
    /// </summary>
    public string? Notes { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private JobOffer() { }

    /// <summary>
    /// Still in play: blocks a second offer to the same candidate.
    /// </summary>
    public bool IsLive => Status is OfferStatus.Draft or OfferStatus.Sent or OfferStatus.Accepted;

    /// <summary>
    /// The candidate can still answer through the link.
    /// </summary>
    public bool CanRespondAt(DateTimeOffset now) => Status == OfferStatus.Sent && LinkExpiresAt > now;

    /// <summary>
    /// Status to show: a sent offer whose link has lapsed shows as expired.
    /// </summary>
    public OfferStatus StatusAt(DateTimeOffset now) =>
        Status == OfferStatus.Sent && LinkExpiresAt <= now ? OfferStatus.Expired : Status;

    /// <summary>
    /// Creates a draft; use <see cref="Entities.Candidate.DraftOffer"/>.
    /// </summary>
    internal static JobOffer Create(int candidateId, int designationId, decimal offeredSalary, DateOnly joiningDate, string? notes)
    {
        var offer = new JobOffer { CandidateId = candidateId, Status = OfferStatus.Draft, IsActive = true };
        offer.Set(designationId, offeredSalary, joiningDate, notes);
        return offer;
    }

    /// <summary>
    /// Changes the terms of a draft.
    /// </summary>
    public void Update(int designationId, decimal offeredSalary, DateOnly joiningDate, string? notes)
    {
        if (Status != OfferStatus.Draft) throw new DomainException(string.Format(RecruitmentMessages.OfferIsNotFormat, "a draft"));
        Set(designationId, offeredSalary, joiningDate, notes);
    }

    /// <summary>
    /// Sends a draft with a new link; use <see cref="Entities.Candidate.SendOffer"/>.
    /// </summary>
    internal void Send(string tokenHash, DateTimeOffset linkExpiresAt, DateTimeOffset at, OfferLetterTerms letter)
    {
        if (Status != OfferStatus.Draft) throw new DomainException(string.Format(RecruitmentMessages.OfferIsNotFormat, "a draft"));
        SetLink(tokenHash, linkExpiresAt, at);
        Letter = letter;
        Status = OfferStatus.Sent;
    }

    /// <summary>
    /// Sends a sent offer again with a new link; the old link stops working.
    /// </summary>
    public void Resend(string tokenHash, DateTimeOffset linkExpiresAt, DateTimeOffset at)
    {
        if (Status != OfferStatus.Sent) throw new DomainException(string.Format(RecruitmentMessages.OfferIsNotFormat, "sent"));
        SetLink(tokenHash, linkExpiresAt, at);
    }

    /// <summary>
    /// Withdraws a draft or sent offer; its link stops working.
    /// </summary>
    internal void Withdraw(DateTimeOffset at)
    {
        if (Status != OfferStatus.Draft && Status != OfferStatus.Sent)
            throw new DomainException(string.Format(RecruitmentMessages.OfferIsNotFormat, "a draft or sent"));
        Status = OfferStatus.Withdrawn;
        TokenHash = null;
        RespondedAt = at;
    }

    /// <summary>
    /// The candidate accepts through a live link.
    /// </summary>
    public void Accept(DateTimeOffset at)
    {
        EnsureCanRespond(at);
        Status = OfferStatus.Accepted;
        RespondedAt = at;
    }

    /// <summary>
    /// The candidate declines through a live link; use <see cref="Entities.Candidate.DeclineOffer"/>.
    /// </summary>
    internal void Decline(string? reason, DateTimeOffset at)
    {
        EnsureCanRespond(at);
        Status = OfferStatus.Declined;
        DeclineReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        RespondedAt = at;
    }

    private void EnsureCanRespond(DateTimeOffset at)
    {
        if (Status != OfferStatus.Sent) throw new DomainException(RecruitmentMessages.OfferAlreadyAnswered);
        if (LinkExpiresAt <= at) throw new DomainException(RecruitmentMessages.OfferLinkExpired);
    }

    private void SetLink(string tokenHash, DateTimeOffset linkExpiresAt, DateTimeOffset at)
    {
        TokenHash = tokenHash;
        LinkExpiresAt = linkExpiresAt;
        SentAt = at;
    }

    private void Set(int designationId, decimal offeredSalary, DateOnly joiningDate, string? notes)
    {
        if (offeredSalary <= 0) throw new DomainException(RecruitmentMessages.OfferedSalaryMustBeGreaterThan);
        DesignationId = designationId;
        OfferedSalary = offeredSalary;
        JoiningDate = joiningDate;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
