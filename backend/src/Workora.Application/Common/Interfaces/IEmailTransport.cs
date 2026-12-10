namespace Workora.Application.Common.Interfaces;

/// <summary>Hands a finished email to the mail server (or, in development, to the log or a folder).</summary>
public interface IEmailTransport
{
    /// <summary>How emails leave: <c>Smtp</c>, <c>Pickup</c> (files in a folder) or <c>Log</c> (not delivered).</summary>
    string Mode { get; }

    /// <summary>Sends the email; throws when the server refuses it.</summary>
    Task SendAsync(EmailEnvelope email, CancellationToken cancellationToken = default);
}

/// <summary>A finished email.</summary>
public sealed record EmailEnvelope(string To, string? ToName, string FromName, string? ReplyTo, string Subject, string HtmlBody, string TextBody,
    string Kind, EmailInlineImage? InlineImage = null);

/// <summary>A picture shown inside the HTML body, referred to as <c>cid:ContentId</c>.</summary>
public sealed record EmailInlineImage(byte[] Bytes, string ContentType, string ContentId);
