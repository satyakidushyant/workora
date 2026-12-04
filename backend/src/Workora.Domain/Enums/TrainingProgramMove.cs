namespace Workora.Domain.Enums;

/// <summary>A change of a training program's status.</summary>
public enum TrainingProgramMove
{
    /// <summary>Draft → Open.</summary>
    Publish = 1,

    /// <summary>Open → Completed; everyone still enrolled is marked as completed.</summary>
    Complete = 2,

    /// <summary>Draft or Open → Cancelled, with a reason.</summary>
    Cancel = 3
}
