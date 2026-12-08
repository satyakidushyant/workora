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

    /// <summary>Signature saved.</summary>
    public const string SignatureSaved = "Signature saved.";

    /// <summary>Photo added.</summary>
    public const string PhotoAdded = "Photo added.";

    /// <summary>Signature or photo removed.</summary>
    public const string FileRemoved = "Removed.";

    /// <summary>Someone else's visit.</summary>
    public const string NotYourVisitFiles = "Only the person on the visit can add or remove its signature and photos.";

    /// <summary>Too late to change.</summary>
    public const string FilesClosed = "The signature and photos can be changed only until the end of the day of the check-out.";

    /// <summary>Photo limit reached.</summary>
    public const string PhotosFull = "A visit can have at most 5 photos.";

    /// <summary>The signature or photo is not there.</summary>
    public const string FileNotFound = "Signature or photo not found.";

    /// <summary>No file sent.</summary>
    public const string FileRequired = "Choose a file.";

    /// <summary>Empty file.</summary>
    public const string FileEmpty = "The file is empty.";

    /// <summary>Signature too large.</summary>
    public const string SignatureTooLarge = "The signature must be at most 512 KB.";

    /// <summary>Photo too large.</summary>
    public const string PhotoTooLarge = "A photo must be at most 5 MB.";

    /// <summary>Signature not a PNG.</summary>
    public const string SignatureNotPng = "The signature must be a PNG image.";

    /// <summary>Photo not an image.</summary>
    public const string PhotoNotImage = "A photo must be a JPG, PNG or WEBP image.";

    /// <summary>Signer missing.</summary>
    public const string SignedByRequired = "Enter the name of the person who signed.";

    /// <summary>Signer too long.</summary>
    public const string SignedByTooLong = "The name of the person who signed is too long.";

    /// <summary>Unknown kind.</summary>
    public const string FileKindInvalid = "Say whether it is the signature or a photo.";

    /// <summary>Support mode without sensitive access.</summary>
    public const string FilesNotAvailableInSupport = "Visit signatures and photos are not available in support mode without access to sensitive data.";

    /// <summary>Page out of range.</summary>
    public const string PageInvalid = "The page must be 1 or more and hold at most 100 visits.";

    /// <summary>Travel allowance (FR-27.3).</summary>
    public const string TravelMonthInvalid = "Choose a month.";
    public const string TravelAllowanceOff = "Your company does not pay a travel allowance.";
    public const string TravelMonthNotOver = "A month's travel allowance can be claimed once the month is over.";
    public const string TravelAlreadyClaimed = "You have already claimed this month's travel allowance.";
    public const string TravelNothingToClaim = "There are no kilometres to claim for this month.";
    public const string TravelBeforeJoining = "This month is before you joined.";
    public const string TravelClaimed = "Travel allowance claimed. It goes for approval like any expense claim.";
    public const string TravelClaimDescriptionFormat = "Travel allowance for {0}: {1:0.0} km on {2} visits at {3:0.00} per km";
    public const string TravelNotClaimed = "Not claimed";
    public const string TravelTotal = "Total";
    public const string TravelClaimSubmitted = "Submitted";
    public const string TravelClaimManagerApproved = "Manager approved";
    public const string TravelClaimFinanceApproved = "Approved for payment";
    public const string TravelClaimReimbursed = "Reimbursed";
    public const string TravelClaimRejected = "Rejected";
}
