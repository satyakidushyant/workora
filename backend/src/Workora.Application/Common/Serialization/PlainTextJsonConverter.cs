using System.Text.Json;
using System.Text.Json.Serialization;

namespace Workora.Application.Common.Serialization;

/// <summary>
/// Reads a string trimmed but not HTML-sanitized, for text the API's sanitizer would spoil, such as the comparisons
/// (<c>&gt;</c>, <c>&lt;</c>) of a pay formula. Use it only on text checked against a strict grammar before it is kept.
/// </summary>
public sealed class PlainTextJsonConverter : JsonConverter<string>
{
    /// <summary>Reads the string, trimmed.</summary>
    /// <param name="reader">The JSON reader.</param>
    /// <param name="typeToConvert">The type to convert.</param>
    /// <param name="options">The serializer options.</param>
    /// <returns>The trimmed string, or null.</returns>
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetString()?.Trim();

    /// <summary>Writes the string as it is.</summary>
    /// <param name="writer">The JSON writer.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="options">The serializer options.</param>
    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}
