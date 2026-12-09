namespace Workora.Application.Common.Interfaces;

/// <summary>Hands text messages to a text message service (FR-37.2).</summary>
public interface ISmsTransport
{
    /// <summary>How texts leave: <c>Http</c> (a text message service), <c>Folder</c> (files in a folder) or <c>Log</c> (not delivered).</summary>
    string Mode { get; }

    /// <summary>Sends the text; throws when the service refuses it.</summary>
    Task SendAsync(SmsEnvelope sms, CancellationToken cancellationToken = default);
}

/// <summary>A text to send: the number in international form, the words and what it is for.</summary>
public sealed record SmsEnvelope(string To, string Body, string Kind, string Reference);
