namespace Workora.Application.Common.Security;

/// <summary>
/// Configuration section <c>ClientInfo</c>: which direct callers are proxies (the web apps' server) whose
/// <c>X-Forwarded-For</c> and <c>X-Client-User-Agent</c> headers name the real browser.
/// </summary>
public sealed class ClientInfoSettings
{
    /// <summary>
    /// Proxy addresses or networks in CIDR form (<c>10.0.0.0/8</c>). Empty means loopback only (<c>127.0.0.0/8</c>, <c>::1</c>).
    /// </summary>
    public string[] TrustedProxies { get; set; } = [];
}
