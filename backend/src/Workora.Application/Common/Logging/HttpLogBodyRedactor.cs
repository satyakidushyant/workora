using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Workora.Shared.Constants.Infrastructure;
using Workora.Shared.Constants.Logging;

namespace Workora.Application.Common.Logging;

/// <summary>
/// Makes an HTTP request or response body safe to log: secret paths are dropped whole, non-JSON bodies (files,
/// form uploads) are reduced to their type and size, secret JSON fields are masked, tokens in URL query strings
/// are masked, and long bodies are cut.
/// </summary>
public static class HttpLogBodyRedactor
{
    /// <summary>Writes the masked body as readable text; it goes to the log only, never to a page.</summary>
    private static readonly JsonSerializerOptions LogJsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly Regex SecretQueryParameter = new(
        HttpLogRedaction.SecretQueryParameterPattern,
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(250));

    /// <summary>
    /// Tells whether a body with this content type is worth reading for the log; only JSON and plain text are.
    /// JSON is masked field by field; plain text only has tokens in URLs masked.
    /// </summary>
    /// <param name="contentType">The body's content type, if any.</param>
    /// <returns><c>true</c> when the body is text that can be logged after redaction.</returns>
    public static bool IsLoggableContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return false;
        }

        return IsJsonContentType(contentType)
            || MediaType(contentType).Equals(ContentTypes.PlainText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Tells whether bodies on this path are never logged at all.
    /// </summary>
    /// <param name="path">The request path.</param>
    /// <returns><c>true</c> when the path carries passwords or tokens in its bodies.</returns>
    public static bool IsRedactedPath(string? path)
        => !string.IsNullOrEmpty(path)
            && HttpLogRedaction.RedactedPaths.Any(p => path.Contains(p, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Describes a body that is not read for the log (a file or form upload) by its type and size only.
    /// </summary>
    /// <param name="contentType">The body's content type, if any.</param>
    /// <param name="length">The body's length, if known.</param>
    /// <returns>The placeholder to log.</returns>
    public static string DescribeOmitted(string? contentType, long? length)
        => length == 0
            ? HttpLogRedaction.EmptyBody
            : string.Format(
                CultureInfo.InvariantCulture,
                HttpLogRedaction.OmittedBodyFormat,
                string.IsNullOrWhiteSpace(contentType) ? HttpLogRedaction.UntypedContent : MediaType(contentType),
                length?.ToString(CultureInfo.InvariantCulture) ?? HttpLogRedaction.UnknownLength);

    /// <summary>
    /// Redacts a text body read from a request or response.
    /// </summary>
    /// <param name="path">The request path.</param>
    /// <param name="contentType">The body's content type, if any.</param>
    /// <param name="body">The body text.</param>
    /// <returns>The text safe to write to the log.</returns>
    public static string Redact(string? path, string? contentType, string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return HttpLogRedaction.EmptyBody;
        }

        if (IsRedactedPath(path))
        {
            return HttpLogRedaction.RedactedBody;
        }

        if (!IsLoggableContentType(contentType))
        {
            return DescribeOmitted(contentType, body.Length);
        }

        if (!IsJsonContentType(contentType))
        {
            return Truncate(MaskQueryParameters(body));
        }

        // JSON that cannot be read (broken, too deep, duplicate keys) cannot be masked field by field: drop it whole.
        return TryMaskJson(body, out var json) ? Truncate(json) : HttpLogRedaction.RedactedBody;
    }

    /// <summary>
    /// Masks token-like query parameters in every URL found in the text.
    /// </summary>
    /// <param name="text">The text to scan.</param>
    /// <returns>The text with those parameter values masked.</returns>
    public static string MaskQueryParameters(string text)
    {
        try
        {
            return SecretQueryParameter.Replace(text, "$1" + HttpLogRedaction.Mask);
        }
        catch (RegexMatchTimeoutException)
        {
            return HttpLogRedaction.RedactedBody;
        }
    }

    private static bool TryMaskJson(string body, out string masked)
    {
        masked = string.Empty;
        try
        {
            if (JsonNode.Parse(body) is not { } root)
            {
                return false;
            }

            masked = (MaskNode(root) ?? root).ToJsonString(LogJsonOptions);
            return true;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Masks a node's secrets in place; returns a replacement only for a string value that changed.</summary>
    private static JsonNode? MaskNode(JsonNode node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var name in obj.Select(p => p.Key).ToList())
                {
                    if (obj[name] is not { } value)
                    {
                        continue;
                    }

                    if (IsSecretField(name))
                    {
                        obj[name] = JsonValue.Create(HttpLogRedaction.Mask);
                    }
                    else if (MaskNode(value) is { } replacement)
                    {
                        obj[name] = replacement;
                    }
                }

                return null;

            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                {
                    if (array[i] is { } item && MaskNode(item) is { } replacement)
                    {
                        array[i] = replacement;
                    }
                }

                return null;

            case JsonValue value when value.TryGetValue<string>(out var text):
                var masked = MaskQueryParameters(text);
                return masked == text ? null : JsonValue.Create(masked);

            default:
                return null;
        }
    }

    private static bool IsJsonContentType(string? contentType)
    {
        var mediaType = MediaType(contentType);
        return mediaType.Equals(ContentTypes.Json, StringComparison.OrdinalIgnoreCase)
            || mediaType.EndsWith(HttpLogRedaction.JsonMediaTypeSuffix, StringComparison.OrdinalIgnoreCase);
    }

    private static string MediaType(string? contentType)
        => string.IsNullOrWhiteSpace(contentType) ? string.Empty : contentType.Split(';', 2)[0].Trim();

    private static bool IsSecretField(string name)
        => HttpLogRedaction.SecretFields.Any(f => name.Equals(f, StringComparison.OrdinalIgnoreCase))
            || HttpLogRedaction.SecretFieldSuffixes.Any(s => name.EndsWith(s, StringComparison.OrdinalIgnoreCase));

    private static string Truncate(string text)
        => text.Length <= HttpLogRedaction.MaxBodyLength
            ? text
            : string.Concat(
                text.AsSpan(0, HttpLogRedaction.MaxBodyLength),
                string.Format(CultureInfo.InvariantCulture, HttpLogRedaction.TruncatedSuffixFormat, text.Length));
}
