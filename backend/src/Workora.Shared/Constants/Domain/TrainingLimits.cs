namespace Workora.Shared.Constants.Domain;

/// <summary>
/// Limits of the training module.
/// </summary>
public static class TrainingLimits
{
    /// <summary>Fewest seats a program can have.</summary>
    public const int CapacityMin = 1;

    /// <summary>Most seats a program can have.</summary>
    public const int CapacityMax = 1000;

    /// <summary>Longest a program can run, in days.</summary>
    public const int MaxDurationDays = 366;

    /// <summary>Most employees nominated in one go.</summary>
    public const int MaxNominations = 500;

    /// <summary>Most employees offered at once when choosing whom to nominate.</summary>
    public const int NomineesShown = 50;

    /// <summary>Lowest and highest score.</summary>
    public const int ScoreMin = 0, ScoreMax = 100;

    /// <summary>Lowest and highest feedback rating.</summary>
    public const int RatingMin = 1, RatingMax = 5;
}
