using Workora.Application.Common.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.API.Services;

/// <summary>Reads the caller's IP address and user agent from the request.</summary>
public sealed class ClientInfo : IClientInfo
{
    private const string Unknown = "unknown";
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>Initializes a new instance of the <see cref="ClientInfo"/> class.</summary>
    public ClientInfo(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private static string Cut(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? Unknown : value.Length <= max ? value : value[..max];

    /// <inheritdoc />
    public string IpAddress => Cut(_httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(), AuditLimits.MaxIpLength);

    /// <inheritdoc />
    public string UserAgent => Cut(_httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString(), AuditLimits.MaxUserAgentLength);
}
