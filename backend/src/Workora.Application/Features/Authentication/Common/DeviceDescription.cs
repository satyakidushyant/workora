using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Application.Features.Authentication.Common;

/// <summary>
/// Turns a user agent into a short readable device name for the own-sessions list (FR-03.6), such as
/// "Chrome on Windows", "Safari on iPhone" or "Workora app". A small hand-written reading of the common browsers;
/// anything it does not know is "Unknown device".
/// </summary>
public static class DeviceDescription
{
    // Order matters: Edge, Opera and Samsung Internet also say "Chrome", Chrome also says "Safari".
    private static readonly (string Marker, string Name)[] Browsers =
    [
        ("Edg/", SessionLimits.Names.Edge),
        ("EdgA/", SessionLimits.Names.Edge),
        ("EdgiOS/", SessionLimits.Names.Edge),
        ("OPR/", SessionLimits.Names.Opera),
        ("OPiOS/", SessionLimits.Names.Opera),
        ("SamsungBrowser/", SessionLimits.Names.SamsungInternet),
        ("Firefox/", SessionLimits.Names.Firefox),
        ("FxiOS/", SessionLimits.Names.Firefox),
        ("CriOS/", SessionLimits.Names.Chrome),
        ("Chrome/", SessionLimits.Names.Chrome),
        ("Safari/", SessionLimits.Names.Safari),
    ];

    // Order matters: iPhone and iPad say "like Mac OS X", Android says "Linux".
    private static readonly (string Marker, string Name)[] Systems =
    [
        ("iPhone", SessionLimits.Names.IPhone),
        ("iPad", SessionLimits.Names.IPad),
        ("Android", SessionLimits.Names.Android),
        ("Windows", SessionLimits.Names.Windows),
        ("CrOS", SessionLimits.Names.ChromeOs),
        ("Macintosh", SessionLimits.Names.MacOs),
        ("Mac OS X", SessionLimits.Names.MacOs),
        ("Linux", SessionLimits.Names.Linux),
    ];

    /// <summary>Describes the device behind a user agent.</summary>
    /// <param name="userAgent">The user agent recorded for the session.</param>
    /// <returns>A short device name.</returns>
    public static string Describe(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return AuthMessages.UnknownDevice;
        }

        if (userAgent.Contains(SessionLimits.AppUserAgentMarker, StringComparison.OrdinalIgnoreCase))
        {
            return AuthMessages.WorkoraApp;
        }

        // A browser user agent starts with "Mozilla/"; tools and servers (curl, node) are not shown as a browser.
        var browser = userAgent.StartsWith(SessionLimits.BrowserUserAgentPrefix, StringComparison.Ordinal) ? Find(Browsers, userAgent) : null;
        var system = Find(Systems, userAgent);

        return (browser, system) switch
        {
            ({ } b, { } s) => string.Format(AuthMessages.BrowserOnSystemFormat, b, s),
            ({ } b, null) => b,
            (null, { } s) => s,
            _ => AuthMessages.UnknownDevice,
        };
    }

    private static string? Find((string Marker, string Name)[] table, string userAgent) =>
        table.FirstOrDefault(entry => userAgent.Contains(entry.Marker, StringComparison.Ordinal)).Name;
}
