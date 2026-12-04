namespace Workora.Domain.Enums;

/// <summary>The subject area of a training program.</summary>
public enum TrainingCategory
{
    /// <summary>Technical skills and tools.</summary>
    Technical = 1,

    /// <summary>Communication, teamwork and similar.</summary>
    SoftSkills = 2,

    /// <summary>Legal and policy training (POSH, data protection).</summary>
    Compliance = 3,

    /// <summary>Health, fire and workplace safety.</summary>
    Safety = 4,

    /// <summary>Training for new joiners.</summary>
    Induction = 5,

    /// <summary>Management and leadership.</summary>
    Leadership = 6,

    /// <summary>Anything else.</summary>
    Other = 7
}
