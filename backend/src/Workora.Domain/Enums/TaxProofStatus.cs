namespace Workora.Domain.Enums;

/// <summary>Where Finance's check of a proof stands.</summary>
public enum TaxProofStatus
{
    /// <summary>Uploaded, not checked yet.</summary>
    Pending = 1,

    /// <summary>Finance accepted it.</summary>
    Verified = 2,

    /// <summary>Finance did not accept it.</summary>
    Rejected = 3
}
