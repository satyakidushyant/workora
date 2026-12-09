namespace Workora.Shared.Constants.Messages;

/// <summary>Messages for attendance devices and their punches (FR-17.2, FR-17.7).</summary>
public static class AttendanceDeviceMessages
{
    public const string NoCompany = "Choose a company first.";
    public const string NotFound = "Device not found.";
    public const string NameRequired = "Give the device a name.";
    public const string NameTooLongFormat = "A device name can be at most {0} characters.";
    public const string SerialTooLongFormat = "A serial number can be at most {0} characters.";
    public const string NameTaken = "Another device in this company already has this name.";
    public const string BranchNotFound = "That branch is not in this company.";
    public const string TooManyDevicesFormat = "A company can have at most {0} devices.";
    public const string Registered = "Device registered. Copy its key now: it is shown only once.";
    public const string Updated = "Device updated.";
    public const string KeyRotated = "New key issued. The old key stops working now. Copy the new one: it is shown only once.";
    public const string Deactivated = "Device turned off. It can no longer send punches.";
    public const string Activated = "Device turned on.";
    public const string KeyMissing = "Send the device key in the X-Device-Key header.";
    public const string KeyInvalid = "This device key is not valid.";
    public const string DeviceOff = "This device is turned off in Workora.";
    public const string OrganizationUnavailable = "This organization cannot take punches right now.";
    public const string Connected = "Device connected.";
    public const string BatchEmpty = "Send at least one punch.";
    public const string BatchTooLargeFormat = "Send at most {0} punches at a time.";
    public const string EmployeeCodeRequired = "Each punch needs an employee code.";
    public const string EmployeeCodeTooLongFormat = "An employee code can be at most {0} characters.";
    public const string PunchTimeRequired = "Each punch needs a time.";
    public const string PunchesReceived = "Punches received.";
    public const string PageSizeFormat = "Choose a page size from 1 to {0}.";
}
