namespace Workora.Domain.Enums;

/// <summary>How a salary revision states the change.</summary>
public enum SalaryRevisionKind
{
    /// <summary>A percentage of the current monthly basic.</summary>
    Percentage = 1,

    /// <summary>An amount added to (or, when negative, taken from) the current monthly basic.</summary>
    Amount = 2
}
