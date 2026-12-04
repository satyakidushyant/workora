namespace Workora.Domain.Enums;

/// <summary>A change of a policy's state.</summary>
public enum PolicyMove
{
    /// <summary>Publishes the draft version.</summary>
    Publish = 1,

    /// <summary>Takes a published policy out of force.</summary>
    Archive = 2,

    /// <summary>Puts an archived policy back in force.</summary>
    Restore = 3,

    /// <summary>Throws away the draft of a new version.</summary>
    DiscardDraft = 4
}
