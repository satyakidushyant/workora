namespace Workora.Domain.Enums;

/// <summary>Where a training program stands. Draft → Open → Completed; Draft or Open → Cancelled.</summary>
public enum TrainingProgramStatus
{
    /// <summary>Being prepared; only HR sees it.</summary>
    Draft = 1,

    /// <summary>Announced: people can be nominated and, if allowed, sign up.</summary>
    Open = 2,

    /// <summary>Held; outcomes are recorded.</summary>
    Completed = 3,

    /// <summary>Called off.</summary>
    Cancelled = 4
}
