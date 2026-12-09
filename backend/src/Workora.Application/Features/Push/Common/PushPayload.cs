using System.Text.Json;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Push.Common;

/// <summary>The JSON the service worker shows: title, body, the page to open and a tag that groups messages.</summary>
public static class PushPayload
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Create(string title, string body, string? url, string tag) => JsonSerializer.Serialize(new
    {
        title = Cut(title.Trim(), PushLimits.TitleMaxLength),
        body = Cut(string.Join(' ', body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), PushLimits.BodyMaxLength),
        url = string.IsNullOrWhiteSpace(url) || !url.StartsWith('/') || url.StartsWith("//") ? "/app/notifications" : url,
        tag,
    }, Json);

    private static string Cut(string value, int max) => value.Length <= max ? value : value[..(max - 1)].TrimEnd() + "…";
}
