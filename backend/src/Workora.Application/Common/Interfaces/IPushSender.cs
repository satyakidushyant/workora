namespace Workora.Application.Common.Interfaces;

/// <summary>Sends encrypted Web Push messages to browsers' push services (FR-37.2).</summary>
public interface IPushSender
{
    /// <summary>Whether VAPID keys are set, so push can be used at all.</summary>
    bool IsConfigured { get; }

    /// <summary>The VAPID public key browsers subscribe with (base64url), or null when push is not set up.</summary>
    string? PublicKey { get; }

    /// <summary>Whether this push address is one Workora sends to (a known push service over HTTPS).</summary>
    bool AcceptsEndpoint(string? endpoint);

    /// <summary>Encrypts the payload for the device and posts it; never throws for a refused message.</summary>
    Task<PushOutcome> SendAsync(PushTarget target, string payload, CancellationToken cancellationToken = default);
}

/// <summary>A device to push to.</summary>
public sealed record PushTarget(int Id, string Endpoint, string P256dh, string Auth);

/// <summary>What a push service said: sent, gone (the device turned push off: delete it), or another error.</summary>
public sealed record PushOutcome(bool Sent, bool Gone, string? Error);

/// <summary>Holds push messages until the background sender sends them (FR-37.2).</summary>
public interface IPushQueue
{
    /// <summary>Adds a message for these devices; the oldest are dropped when the queue is full.</summary>
    void Enqueue(PushJob job);

    /// <summary>Waits for and takes the next message.</summary>
    ValueTask<PushJob> DequeueAsync(CancellationToken cancellationToken);
}

/// <summary>One message for one or more devices.</summary>
public sealed record PushJob(IReadOnlyList<PushTarget> Targets, string Payload);
