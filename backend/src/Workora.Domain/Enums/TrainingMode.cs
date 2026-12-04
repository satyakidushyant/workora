namespace Workora.Domain.Enums;

/// <summary>How a training program is delivered.</summary>
public enum TrainingMode
{
    /// <summary>In person at a company location.</summary>
    Classroom = 1,

    /// <summary>A live online session or course.</summary>
    Online = 2,

    /// <summary>Run by an outside institute at their premises.</summary>
    External = 3
}
