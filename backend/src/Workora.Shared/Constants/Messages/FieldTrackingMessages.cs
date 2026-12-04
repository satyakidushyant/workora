namespace Workora.Shared.Constants.Messages;

/// <summary>User-facing messages for field tracking.</summary>
public static class FieldTrackingMessages
{
    /// <summary>The visit is not there or not the caller's to see.</summary>
    public const string VisitNotFound = "Visit not found.";

    /// <summary>Check-in done.</summary>
    public const string CheckedIn = "Checked in.";

    /// <summary>Check-out done.</summary>
    public const string CheckedOut = "Checked out.";

    /// <summary>Pings stored.</summary>
    public const string PingsRecorded = "Location saved.";

    /// <summary>A second visit while one is open.</summary>
    public const string VisitAlreadyOpenFormat = "You are still checked in at {0}. Check out first.";

    /// <summary>Checking out a visit already closed.</summary>
    public const string AlreadyCheckedOut = "This visit is already checked out.";

    /// <summary>Someone else's visit.</summary>
    public const string NotYourVisit = "Only the person on the visit can check out.";

    /// <summary>No permission to see this person's field work.</summary>
    public const string ActionNotAllowed = "You cannot see this person's field work.";

    /// <summary>The person is not there.</summary>
    public const string EmployeeNotFound = "Employee not found.";

    /// <summary>Client name missing.</summary>
    public const string ClientNameRequired = "Enter the client's name.";

    /// <summary>Client name too long.</summary>
    public const string ClientNameTooLong = "The client's name is too long.";

    /// <summary>Purpose missing.</summary>
    public const string PurposeRequired = "Enter the purpose of the visit.";

    /// <summary>Purpose too long.</summary>
    public const string PurposeTooLong = "The purpose is too long.";

    /// <summary>Address too long.</summary>
    public const string AddressTooLong = "The address is too long.";

    /// <summary>Notes too long.</summary>
    public const string NotesTooLong = "The notes are too long.";

    /// <summary>Latitude outside -90 to 90.</summary>
    public const string LatitudeInvalid = "The latitude must be between -90 and 90.";

    /// <summary>Longitude outside -180 to 180.</summary>
    public const string LongitudeInvalid = "The longitude must be between -180 and 180.";

    /// <summary>Location half given.</summary>
    public const string LocationIncomplete = "Send both latitude and longitude, or neither.";

    /// <summary>Accuracy out of range.</summary>
    public const string AccuracyInvalid = "The accuracy must be between 0 and 100000 metres.";

    /// <summary>Battery out of range.</summary>
    public const string BatteryInvalid = "The battery level must be between 0 and 100.";

    /// <summary>No pings.</summary>
    public const string PingsRequired = "Send at least one location.";

    /// <summary>Too many pings.</summary>
    public const string PingsTooMany = "Send at most 100 locations at a time.";

    /// <summary>Bad id.</summary>
    public const string ValidIdRequired = "A valid id is required.";

    /// <summary>From after to.</summary>
    public const string RangeInvalid = "The start date must be on or before the end date.";

    /// <summary>Range too long.</summary>
    public const string RangeTooLong = "Choose at most 92 days.";

    /// <summary>Page out of range.</summary>
    public const string PageInvalid = "The page must be 1 or more and hold at most 100 visits.";
}
