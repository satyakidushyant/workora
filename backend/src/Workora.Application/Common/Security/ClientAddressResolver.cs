using System.Net;
using System.Net.Sockets;

namespace Workora.Application.Common.Security;

/// <summary>
/// Works out the caller's IP address and user agent. Requests from a trusted proxy (the web apps' server, which signs
/// in on the browser's behalf) carry the browser's address in the first <c>X-Forwarded-For</c> entry and its user agent
/// in <c>X-Client-User-Agent</c>; from any other caller those headers are ignored and the connection's values count.
/// </summary>
public static class ClientAddressResolver
{
    private static readonly IReadOnlyList<IPNetwork> Loopback =
    [
        new IPNetwork(IPAddress.Parse("127.0.0.0"), 8),
        new IPNetwork(IPAddress.IPv6Loopback, 128),
    ];

    /// <summary>
    /// Reads the trusted proxy list: single addresses and CIDR networks; entries that do not parse are left out.
    /// An empty (or wholly invalid) list means loopback only.
    /// </summary>
    /// <param name="entries">The configured entries.</param>
    /// <returns>The trusted networks.</returns>
    public static IReadOnlyList<IPNetwork> ParseTrusted(IEnumerable<string>? entries)
    {
        var networks = new List<IPNetwork>();
        foreach (var entry in entries ?? [])
        {
            var text = entry?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            if (text.Contains('/') && IPNetwork.TryParse(text, out var network))
            {
                networks.Add(network);
            }
            else if (IPAddress.TryParse(text, out var address))
            {
                address = Normalize(address);
                networks.Add(new IPNetwork(address, address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128));
            }
        }

        return networks.Count == 0 ? Loopback : networks;
    }

    /// <summary>Whether the direct caller is one of the trusted proxies.</summary>
    /// <param name="remote">The connection's remote address.</param>
    /// <param name="trusted">The trusted networks.</param>
    /// <returns><c>true</c> when its headers may be believed.</returns>
    public static bool IsTrusted(IPAddress? remote, IReadOnlyList<IPNetwork> trusted)
    {
        if (remote is null)
        {
            return false;
        }

        var address = Normalize(remote);
        return trusted.Any(n => n.Contains(address));
    }

    /// <summary>
    /// The caller's IP address: the first <c>X-Forwarded-For</c> address when the direct caller is trusted and the header
    /// holds a valid address, otherwise the connection's address.
    /// </summary>
    /// <param name="remote">The connection's remote address.</param>
    /// <param name="forwardedFor">The <c>X-Forwarded-For</c> header.</param>
    /// <param name="trusted">The trusted networks.</param>
    /// <returns>The address as text, or <c>null</c> when not known.</returns>
    public static string? IpAddress(IPAddress? remote, string? forwardedFor, IReadOnlyList<IPNetwork> trusted)
    {
        if (IsTrusted(remote, trusted) && FirstForwarded(forwardedFor) is { } forwarded)
        {
            return forwarded.ToString();
        }

        return remote is null ? null : Normalize(remote).ToString();
    }

    /// <summary>
    /// The caller's user agent: <c>X-Client-User-Agent</c> when the direct caller is trusted and sent it, otherwise the
    /// request's own <c>User-Agent</c>.
    /// </summary>
    /// <param name="remote">The connection's remote address.</param>
    /// <param name="userAgent">The request's <c>User-Agent</c> header.</param>
    /// <param name="clientUserAgent">The <c>X-Client-User-Agent</c> header.</param>
    /// <param name="trusted">The trusted networks.</param>
    /// <returns>The user agent, or <c>null</c> when not known.</returns>
    public static string? UserAgent(IPAddress? remote, string? userAgent, string? clientUserAgent, IReadOnlyList<IPNetwork> trusted) =>
        IsTrusted(remote, trusted) && !string.IsNullOrWhiteSpace(clientUserAgent) ? clientUserAgent.Trim() : userAgent;

    private static IPAddress? FirstForwarded(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        var first = header.Split(',')[0].Trim();
        if (IPAddress.TryParse(first, out var address))
        {
            return Normalize(address);
        }

        // "203.0.113.7:51234" or "[2001:db8::1]:443"
        return IPEndPoint.TryParse(first, out var endPoint) ? Normalize(endPoint.Address) : null;
    }

    private static IPAddress Normalize(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
}
