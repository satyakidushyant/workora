namespace Workora.Domain.Enums;

/// <summary>How a punch reached Workora.</summary>
public enum PunchSource
{
    /// <summary>Sent by a registered device with its key.</summary>
    Device = 1,

    /// <summary>Uploaded by HR, for example from a device's export file.</summary>
    Upload = 2
}
