namespace Workora.Domain.Enums;

/// <summary>Where a policy stands.</summary>
public enum PolicyStatus
{
    /// <summary>Never published; only HR sees it.</summary>
    Draft = 1,

    /// <summary>Published: employees see the current version.</summary>
    Published = 2,

    /// <summary>No longer in force; acknowledgments are kept.</summary>
    Archived = 3
}
