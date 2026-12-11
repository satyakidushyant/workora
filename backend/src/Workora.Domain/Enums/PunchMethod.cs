namespace Workora.Domain.Enums;

/// <summary>How a check-in or check-out time was made (FR-17.6).</summary>
public enum PunchMethod
{
    /// <summary>The employee checked in or out in Workora (web or phone), with location and selfie when the company asks for them.</summary>
    Web = 1,

    /// <summary>A biometric, card or face device, or a file exported from one.</summary>
    Device = 2,

    /// <summary>Entered by HR.</summary>
    Manual = 3,

    /// <summary>Set by an approved correction request.</summary>
    Correction = 4,

    /// <summary>Imported by HR from a file.</summary>
    Import = 5,

    /// <summary>The employee scanned the changing QR code on a gate screen with their phone, signed in to Workora.</summary>
    Qr = 6
}
