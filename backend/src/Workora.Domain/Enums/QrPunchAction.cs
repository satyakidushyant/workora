namespace Workora.Domain.Enums;

/// <summary>What a QR scan did to the employee's day (FR-17.6).</summary>
public enum QrPunchAction
{
    /// <summary>The scan checked the employee in.</summary>
    CheckIn = 1,

    /// <summary>The scan checked the employee out.</summary>
    CheckOut = 2,

    /// <summary>The scan came too soon after the last punch and changed nothing.</summary>
    None = 3
}
