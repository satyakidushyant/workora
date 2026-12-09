using System.Text;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.TextMessages.Common;

/// <summary>Mobile numbers and the words of a text (FR-37.2).</summary>
public static class SmsText
{
    /// <summary>
    /// The number in international form (+ and 8–15 digits), or null when it is not a usable mobile number.
    /// A 10-digit local number (or one with a leading 0) gets the default country code.
    /// </summary>
    public static string? Number(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var text = raw.Trim();
        var plus = text.StartsWith('+');
        var digits = new StringBuilder();
        foreach (var c in plus ? text[1..] : text)
        {
            if (char.IsAsciiDigit(c)) digits.Append(c);
            else if (c is not (' ' or '-' or '(' or ')' or '.')) return null;
        }

        var d = digits.ToString();
        if (!plus && d.StartsWith("00")) d = d[2..];
        else if (!plus && d.Length == SmsLimits.LocalDigits + 1 && d[0] == '0') d = SmsLimits.DefaultCountryCode + d[1..];
        else if (!plus && d.Length == SmsLimits.LocalDigits) d = SmsLimits.DefaultCountryCode + d;
        else if (!plus && !d.StartsWith(SmsLimits.DefaultCountryCode)) return null;
        if (d.Length < SmsLimits.NumberMinDigits || d.Length > SmsLimits.NumberMaxDigits || d[0] == '0') return null;
        return "+" + d;
    }

    /// <summary>"Company: Title. Message", cut to two SMS parts.</summary>
    public static string Compose(string company, string title, string message)
    {
        var head = title.Trim();
        if (head.Length > 0 && !".!?".Contains(head[^1])) head += ".";
        var body = $"{company.Trim()}: {head} {Flat(message)}".Trim();
        return body.Length <= SmsLimits.BodyMaxLength ? body : body[..(SmsLimits.BodyMaxLength - 1)].TrimEnd() + "…";
    }

    /// <summary>Shows only the last digits of a number, for logs.</summary>
    public static string Masked(string number) => number.Length <= 4 ? number : new string('•', number.Length - 4) + number[^4..];

    private static string Flat(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
