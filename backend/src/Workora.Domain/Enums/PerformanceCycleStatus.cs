namespace Workora.Domain.Enums;

/// <summary>State of a review cycle.</summary>
public enum PerformanceCycleStatus
{
    /// <summary>Reviews can be written.</summary>
    Open = 1,

    /// <summary>Every review is final; nothing changes any more.</summary>
    Closed = 2
}
