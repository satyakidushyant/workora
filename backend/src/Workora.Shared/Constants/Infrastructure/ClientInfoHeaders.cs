namespace Workora.Shared.Constants.Infrastructure;

/// <summary>
/// Headers and configuration keys for the caller's address and browser when requests come through the web apps'
/// server (BFF), see <c>ClientInfo</c> in the API.
/// </summary>
public static class ClientInfoHeaders
{
    /// <summary>Configuration section: <c>ClientInfo:TrustedProxies</c> lists the proxy addresses or networks (CIDR) whose headers are believed.</summary>
    public const string SectionName = "ClientInfo";

    /// <summary>Header with the browser's user agent, set by a trusted proxy.</summary>
    public const string ClientUserAgentHeader = "X-Client-User-Agent";

    /// <summary>Header with the client address chain; the first address is the browser's.</summary>
    public const string ForwardedForHeader = "X-Forwarded-For";
}
