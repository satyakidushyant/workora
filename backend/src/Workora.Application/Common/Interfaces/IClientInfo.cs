namespace Workora.Application.Common.Interfaces;

/// <summary>The address and browser of the current request, for sign-in history and the audit trail.</summary>
public interface IClientInfo
{
    /// <summary>The caller's IP address, or "unknown".</summary>
    string IpAddress { get; }

    /// <summary>The caller's user agent, or "unknown".</summary>
    string UserAgent { get; }
}
