using System.Net;
using Microsoft.Extensions.Options;
using Workora.Application.Common.Interfaces;
using Workora.Application.Common.Security;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.API.Services;

/// <summary>
/// Reads the caller's IP address and user agent from the request. When the direct caller is a trusted proxy
/// (<c>ClientInfo:TrustedProxies</c>, loopback by default) such as the web apps' server, the browser's values come from
/// <c>X-Forwarded-For</c> (first address) and <c>X-Client-User-Agent</c>; from anyone else those headers are ignored.
/// </summary>
public sealed class ClientInfo : IClientInfo
{
    private const string Unknown = "unknown";
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IReadOnlyList<IPNetwork> _trustedProxies;

    /// <summary>Initializes a new instance of the <see cref="ClientInfo"/> class.</summary>
    /// <param name="httpContextAccessor">The HTTP context accessor.</param>
    /// <param name="settings">The trusted proxy settings.</param>
    public ClientInfo(IHttpContextAccessor httpContextAccessor, IOptions<ClientInfoSettings> settings)
    {
        _httpContextAccessor = httpContextAccessor;
        _trustedProxies = ClientAddressResolver.ParseTrusted(settings.Value.TrustedProxies);
    }

    private static string Cut(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? Unknown : value.Length <= max ? value : value[..max];

    /// <inheritdoc />
    public string IpAddress
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            return Cut(
                ClientAddressResolver.IpAddress(
                    context?.Connection.RemoteIpAddress,
                    context?.Request.Headers[ClientInfoHeaders.ForwardedForHeader].ToString(),
                    _trustedProxies),
                AuditLimits.MaxIpLength);
        }
    }

    /// <inheritdoc />
    public string UserAgent
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            return Cut(
                ClientAddressResolver.UserAgent(
                    context?.Connection.RemoteIpAddress,
                    context?.Request.Headers.UserAgent.ToString(),
                    context?.Request.Headers[ClientInfoHeaders.ClientUserAgentHeader].ToString(),
                    _trustedProxies),
                AuditLimits.MaxUserAgentLength);
        }
    }
}
