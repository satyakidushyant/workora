namespace Workora.Domain.Enums;

/// <summary>Who wrote an assistant answer.</summary>
public enum AssistantSource
{
    /// <summary>Workora's built-in question matching; nothing leaves Workora.</summary>
    BuiltIn = 1,

    /// <summary>Claude, using Workora's tools as the caller.</summary>
    Claude = 2
}
