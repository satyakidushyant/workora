namespace Workora.Domain.Enums;

/// <summary>How a repair ended.</summary>
public enum AssetRepairOutcome
{
    /// <summary>It came back working and went back into stock.</summary>
    Fixed = 1,

    /// <summary>It could not be repaired and was retired.</summary>
    WrittenOff = 2
}
