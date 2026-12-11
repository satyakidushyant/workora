namespace Workora.Shared.Constants.Domain;

/// <summary>Limits of the own-sessions list (FR-03.6) and the names its device descriptions use.</summary>
public static class SessionLimits
{
    /// <summary>Most sessions listed at once.</summary>
    public const int MaxListed = 100;

    /// <summary>How long a session's active or ended state is cached for the per-request check, in seconds.</summary>
    public const int StateCacheSeconds = 60;

    /// <summary>Text in a user agent that marks the Workora mobile app.</summary>
    public const string AppUserAgentMarker = "Workora";

    /// <summary>How every browser user agent starts; other callers (scripts, servers) are not shown as a browser.</summary>
    public const string BrowserUserAgentPrefix = "Mozilla/";

    /// <summary>Browser and system names shown in a device description.</summary>
    public static class Names
    {
        /// <summary>Microsoft Edge.</summary>
        public const string Edge = "Edge";

        /// <summary>Opera.</summary>
        public const string Opera = "Opera";

        /// <summary>Samsung Internet.</summary>
        public const string SamsungInternet = "Samsung Internet";

        /// <summary>Mozilla Firefox.</summary>
        public const string Firefox = "Firefox";

        /// <summary>Google Chrome.</summary>
        public const string Chrome = "Chrome";

        /// <summary>Apple Safari.</summary>
        public const string Safari = "Safari";

        /// <summary>An iPhone.</summary>
        public const string IPhone = "iPhone";

        /// <summary>An iPad.</summary>
        public const string IPad = "iPad";

        /// <summary>Android.</summary>
        public const string Android = "Android";

        /// <summary>Windows.</summary>
        public const string Windows = "Windows";

        /// <summary>ChromeOS.</summary>
        public const string ChromeOs = "ChromeOS";

        /// <summary>macOS.</summary>
        public const string MacOs = "macOS";

        /// <summary>Linux.</summary>
        public const string Linux = "Linux";
    }
}
