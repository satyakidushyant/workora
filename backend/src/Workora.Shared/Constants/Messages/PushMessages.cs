namespace Workora.Shared.Constants.Messages;

/// <summary>Messages of browser push notifications (FR-37.2).</summary>
public static class PushMessages
{
    public const string EndpointRequired = "The browser gave no push address.";

    public const string EndpointNotAllowed = "This browser's push service is not one Workora sends to.";

    public const string KeysInvalid = "The browser's push keys are not valid.";

    public const string LabelTooLong = "The device name must be at most 100 characters.";

    public const string NotSetUp = "Push notifications are not set up on this Workora.";

    public const string TooManyDevicesFormat = "You can get push notifications on at most {0} devices. Turn them off on one first.";

    public const string Subscribed = "Push notifications are on for this device.";

    public const string Unsubscribed = "Push notifications are off for this device.";

    public const string NotFound = "Device not found.";

    public const string NoDevices = "Turn on push notifications on this device first.";

    public const string TestSentFormat = "A test notification is on its way to {0} device(s).";

    public const string TestTitle = "Test notification";

    public const string TestBody = "Push notifications work on this device.";
}
