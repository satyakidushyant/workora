namespace Workora.Shared.Constants.Messages;

/// <summary>Messages for QR points and QR check-in (FR-17.6).</summary>
public static class QrPointMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string NotFound = "QR point not found.";
    public const string NameRequired = "Give the QR point a name.";
    public const string NameLengthFormat = "A QR point name must be {0} to {1} characters.";
    public const string NameTaken = "Another QR point in this company already has this name.";
    public const string BranchNotFound = "That branch is not in this company.";
    public const string TooManyPointsFormat = "A company can have at most {0} QR points.";
    public const string Created = "QR point added. Open its display link on the gate screen now: the link is shown only once.";
    public const string Updated = "QR point updated.";
    public const string LinkRenewed = "New display link made. The old link and its codes stop working now. Open the new link on the gate screen: it is shown only once.";
    public const string Deactivated = "QR point turned off. Its screen shows no code and its codes are refused.";
    public const string Activated = "QR point turned on.";
    public const string KeyMissing = "Send the display key in the X-QR-Point-Key header.";
    public const string KeyInvalid = "This display link is not valid. Ask HR for a new one.";
    public const string PointOff = "This QR point is turned off in Workora.";
    public const string OrganizationUnavailable = "This organization cannot take check-ins right now.";
    public const string CodeRequired = "Scan the code on the screen.";
    public const string CodeTooLongFormat = "A code can be at most {0} characters.";
    public const string CodeExpired = "This code has expired. Scan the code on the screen again.";
    public const string OtherCompany = "This code is for another company.";

    /// <summary>An employee scanned the code of a point HR has turned off.</summary>
    public const string ScanPointOff = "This QR point is turned off. Ask HR, or check in from your dashboard.";
    public const string OtherBranchFormat = "This code is for the {0} branch.";
    public const string AlreadyCheckedInAndOut = "You have already checked in and out today.";
    public const string AlreadyCheckedInAtFormat = "Already checked in at {0}.";
    public const string AlreadyCheckedOutAtFormat = "Already checked out at {0}.";
}
