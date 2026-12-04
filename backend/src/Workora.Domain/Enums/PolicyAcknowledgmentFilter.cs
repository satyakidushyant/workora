namespace Workora.Domain.Enums;

/// <summary>Filter of the acknowledgment report.</summary>
public enum PolicyAcknowledgmentFilter
{
    /// <summary>Employees who acknowledged the current version.</summary>
    Acknowledged = 1,

    /// <summary>Employees who have not yet.</summary>
    Pending = 2
}
