namespace Workora.Shared.Constants.Messages;

/// <summary>Messages for the location and selfie taken with a web check-in or check-out (FR-17.1).</summary>
public static class PunchCaptureMessages
{
    public const string PositionInvalid = "That is not a position on the map.";
    public const string LocationNeeded = "Your company records where you check in and out. Allow this browser to use your location and try again.";
    public const string LocationTooRoughFormat = "Your location is only known to within {0} m. Move to a spot with a better signal, or turn on precise location, and try again.";
    public const string TooFarFormat = "You are about {0} m from {1}. Check in and out within {2} m of it.";
    public const string SelfieNeeded = "Your company asks for a selfie with each check-in and check-out. Take one and try again.";
    public const string SelfieNotImage = "A selfie must be a JPG, PNG or WEBP photo.";
    public const string SelfieTooLarge = "A selfie can be at most 5 MB.";
    public const string SelfieEmpty = "The selfie is empty.";
    public const string LatitudeInvalid = "Latitude must be between -90 and 90.";
    public const string LongitudeInvalid = "Longitude must be between -180 and 180.";
    public const string AccuracyInvalid = "Accuracy cannot be negative.";
    public const string LocationIncomplete = "Send both latitude and longitude, or neither.";
    public const string RadiusRangeFormat = "The radius must be from {0} to {1} m.";
    public const string RadiusNeedsLocation = "Set the branch's latitude and longitude to use a radius.";
    public const string SelfieNotFound = "There is no selfie for this check-in or check-out.";
    public const string RecordNotFound = "Attendance record not found.";
    public const string SelfiesNotAvailableInSupport = "Selfies are not shown in support mode without access to sensitive data.";
}
