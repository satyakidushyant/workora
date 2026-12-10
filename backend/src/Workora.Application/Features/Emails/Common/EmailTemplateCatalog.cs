using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Emails.Common;

/// <summary>Workora's wording of one kind of email, its placeholders and sample values for a preview.</summary>
public sealed record EmailTemplateDefinition(EmailKind Kind, string Name, string Description, string Subject, string Body,
    IReadOnlyDictionary<string, string> Placeholders, bool Editable, bool NeedsLink);

/// <summary>
/// Workora's wording of every email and how wording is filled in (FR-37.4). Wording is plain text: values and text are escaped for
/// the HTML part, line breaks kept and web addresses made links, so a company's wording cannot add markup.
/// </summary>
public static partial class EmailTemplateCatalog
{
    private static readonly IReadOnlyDictionary<string, string> NotificationPlaceholders = new Dictionary<string, string>
    {
        ["name"] = "Asha Kumar",
        ["title"] = "Leave approved",
        ["message"] = "Your leave from 12 Jan 2027 to 14 Jan 2027 was approved.",
        ["link"] = "https://app.workora.com/app/leave/my",
        ["company"] = "Acme Private Limited",
    };

    private static readonly IReadOnlyDictionary<string, string> OfferPlaceholders = new Dictionary<string, string>
    {
        ["candidateName"] = "Ravi Shah",
        ["company"] = "Acme Private Limited",
        ["link"] = "https://app.workora.com/offer?token=sample",
        ["expiresOn"] = "20 Jan 2027",
    };

    /// <summary>Every kind of email.</summary>
    public static readonly IReadOnlyList<EmailTemplateDefinition> All = new[]
    {
        new EmailTemplateDefinition(EmailKind.Notification, "Notifications",
            "Sent with each notification to people with an email address, when email notifications are on.",
            "{{title}}",
            "Hello {{name}},\n\n{{message}}\n\nOpen it in Workora: {{link}}\n\n{{company}}",
            NotificationPlaceholders, true, false),
        new EmailTemplateDefinition(EmailKind.OfferLetter, "Offer letter",
            "Sent to a candidate with the link to read and answer their offer.",
            "Your offer from {{company}}",
            "Dear {{candidateName}},\n\n{{company}} is pleased to make you an offer. Read it and let us know your answer here:\n{{link}}\n\n"
                + "The link works until {{expiresOn}}.\n\nWith best wishes,\n{{company}}",
            OfferPlaceholders, true, true),
        new EmailTemplateDefinition(EmailKind.PasswordReset, "Password reset", "Workora's own email with a link to choose a new password.",
            "Reset your Workora password",
            "Hello,\n\nSomeone asked to reset the password of your Workora account. Choose a new one here:\n{{link}}\n\n"
                + "If it was not you, ignore this email; your password stays as it is.",
            new Dictionary<string, string> { ["link"] = "https://app.workora.com/reset-password?token=sample" }, false, true),
        new EmailTemplateDefinition(EmailKind.Welcome, "Welcome", "Workora's own welcome to a new account.",
            "Welcome to Workora", "Hello {{name}},\n\nYour Workora account is ready.",
            new Dictionary<string, string> { ["name"] = "Asha Kumar" }, false, false),
        new EmailTemplateDefinition(EmailKind.AccountLocked, "Account locked",
            "Workora's own email to a person whose account was locked after wrong passwords.",
            "Your Workora account is locked",
            "Hello {{name}},\n\nSomeone entered a wrong password for your Workora account {{attempts}} times in a row, so it is locked until "
                + "{{until}}. The last try came from {{ip}} ({{browser}}).\n\nIf it was you, wait until then or choose a new password here:\n"
                + "{{link}}\n\nIf it was not you, choose a new password and tell your administrator.",
            new Dictionary<string, string>
            {
                ["name"] = "Asha Kumar", ["attempts"] = "5", ["until"] = "12 Jan 2027, 10:45 UTC", ["ip"] = "203.0.113.7",
                ["browser"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)", ["link"] = "https://app.workora.com/forgot-password",
            }, false, true),
        new EmailTemplateDefinition(EmailKind.PlatformBroadcast, "Workora notice",
            "Workora's own notice to the TenantAdmins of an organization, such as planned maintenance.",
            "{{title}}",
            "Hello {{name}},\n\n{{message}}\n\nOpen Workora: {{link}}\n\nThe Workora team",
            new Dictionary<string, string>
            {
                ["name"] = "Asha Kumar", ["title"] = "Maintenance: Workora is offline on Sunday from 2:00 to 3:00",
                ["message"] = "We are upgrading the servers. Attendance punches made in that hour are kept on the phone and sent afterwards.",
                ["link"] = "https://app.workora.com/app",
            }, false, true),
        new EmailTemplateDefinition(EmailKind.Test, "Test", "Sent from the email settings to check that email works.",
            "Test email from {{company}}",
            "Hello {{name}},\n\nThis is a test email from Workora. If you can read it, email from {{company}} is working.",
            new Dictionary<string, string> { ["name"] = "Asha Kumar", ["company"] = "Acme Private Limited" }, false, false),
    };

    /// <summary>The kinds a company may word itself.</summary>
    public static IEnumerable<EmailTemplateDefinition> Editable => All.Where(d => d.Editable);

    /// <summary>Workora's wording of a kind.</summary>
    public static EmailTemplateDefinition Get(EmailKind kind) => All.First(d => d.Kind == kind);

    [GeneratedRegex(@"\{\{\s*(\w+)\s*\}\}")]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex(@"https?://[^\s<>""']+")]
    private static partial Regex LinkPattern();

    /// <summary>The placeholders used in <paramref name="text"/> that the kind does not know, in order, once each.</summary>
    public static IReadOnlyList<string> UnknownPlaceholders(EmailTemplateDefinition definition, string? text) =>
        PlaceholderPattern().Matches(text ?? string.Empty).Select(m => m.Groups[1].Value)
            .Where(p => !definition.Placeholders.ContainsKey(p)).Distinct(StringComparer.Ordinal).ToList();

    /// <summary>Whether <paramref name="text"/> uses the placeholder.</summary>
    public static bool Uses(string? text, string placeholder) =>
        PlaceholderPattern().Matches(text ?? string.Empty).Any(m => m.Groups[1].Value == placeholder);

    /// <summary>The text with each placeholder replaced by its value (unknown or missing ones by nothing).</summary>
    public static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
        PlaceholderPattern().Replace(text, m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : string.Empty);

    /// <summary>A filled subject on one line.</summary>
    public static string Subject(string subject, IReadOnlyDictionary<string, string> values) =>
        Regex.Replace(Fill(subject, values), @"\s+", " ").Trim();

    /// <summary>The company logo inside an email: an inline picture the sender attaches (FR-06.7).</summary>
    public static readonly string LogoTag =
        $"<img src=\"cid:{CompanyLimits.LogoContentId}\" alt=\"\" style=\"display:block;max-height:48px;max-width:180px;margin:0 0 12px\">";

    /// <summary>The filled body as plain text and as simple HTML under the sender's name (and the company logo when it has one).</summary>
    public static (string Text, string Html) Body(string body, IReadOnlyDictionary<string, string> values, string fromName, bool withLogo = false)
    {
        var text = Fill(body, values).Replace("\r\n", "\n").Trim();
        var escaped = WebUtility.HtmlEncode(text);
        var linked = LinkPattern().Replace(escaped, m => $"<a href=\"{m.Value}\" style=\"color:#2563eb\">{m.Value}</a>");
        var html = new StringBuilder()
            .Append("<!DOCTYPE html><html><body style=\"margin:0;padding:24px;background:#f8fafc;font-family:Arial,Helvetica,sans-serif;color:#0f172a\">")
            .Append("<div style=\"max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:8px;padding:24px\">")
            .Append(withLogo ? LogoTag : string.Empty)
            .Append("<p style=\"margin:0 0 16px;font-weight:bold;color:#334155\">").Append(WebUtility.HtmlEncode(fromName)).Append("</p>")
            .Append("<div style=\"font-size:14px;line-height:1.6\">").Append(linked.Replace("\n", "<br>")).Append("</div>")
            .Append("</div></body></html>")
            .ToString();
        return (text, html);
    }
}
