using Workora.Domain.Common;
using Workora.Shared.Constants.Domain;

namespace Workora.Domain.Entities;

/// <summary>A browser or device on which a person gets push notifications (FR-37.2).</summary>
public class PushSubscription : TenantOptionalEntity
{
    /// <summary>The person.</summary>
    public int UserId { get; private set; }

    /// <summary>The push service address the browser gave.</summary>
    public string Endpoint { get; private set; } = null!;

    /// <summary>The browser's public key (base64url).</summary>
    public string P256dh { get; private set; } = null!;

    /// <summary>The browser's auth secret (base64url).</summary>
    public string Auth { get; private set; } = null!;

    /// <summary>A name for the device, such as "Chrome on Windows".</summary>
    public string? Label { get; private set; }

    /// <summary>When push was turned on (or last renewed) on the device.</summary>
    public DateTimeOffset SubscribedAt { get; private set; }

    private PushSubscription() { }

    public static PushSubscription Create(int userId, string endpoint, string p256dh, string auth, string? label, DateTimeOffset at) => new()
    {
        UserId = userId,
        Endpoint = endpoint.Trim(),
        P256dh = p256dh.Trim(),
        Auth = auth.Trim(),
        Label = Clean(label),
        SubscribedAt = at,
        IsActive = true
    };

    /// <summary>The browser renewed its keys or the person renamed the device.</summary>
    public void Renew(string p256dh, string auth, string? label, DateTimeOffset at)
    {
        P256dh = p256dh.Trim();
        Auth = auth.Trim();
        Label = Clean(label) ?? Label;
        SubscribedAt = at;
    }

    private static string? Clean(string? label) =>
        string.IsNullOrWhiteSpace(label) ? null : label.Trim().Length <= PushLimits.LabelMaxLength ? label.Trim() : label.Trim()[..PushLimits.LabelMaxLength];
}
