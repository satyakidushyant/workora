namespace Workora.Domain.Enums;

/// <summary>Why a colleague is out today on the employee dashboard. Sent to the client as a camel-case word ("leave", "field").</summary>
public enum OutOfOfficeReason
{
    /// <summary>On approved leave.</summary>
    Leave = 1,

    /// <summary>Out on a field visit.</summary>
    Field = 2
}
