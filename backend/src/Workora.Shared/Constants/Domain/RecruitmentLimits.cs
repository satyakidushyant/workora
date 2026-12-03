namespace Workora.Shared.Constants.Domain;

/// <summary>Limits on recruitment.</summary>
public static class RecruitmentLimits
{
    /// <summary>How long an offer link works (FR-14.1), in days.</summary>
    public const int OfferLinkDays = 7;

    /// <summary>How far back an interview can be recorded as scheduled, in days.</summary>
    public const int InterviewMaxDaysBack = 7;

    /// <summary>Random bytes in an offer link token.</summary>
    public const int OfferTokenBytes = 32;
}
