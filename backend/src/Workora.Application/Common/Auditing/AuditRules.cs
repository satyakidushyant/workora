using System.Globalization;
using System.Text.Json;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Common.Auditing;

/// <summary>One field of an audit entry: its value before and after (null when it had none).</summary>
public sealed record AuditChange(string Field, string? Old, string? New);

/// <summary>
/// What the audit trail records and how. Pure: which records are left out, which fields are noise, which are secret and
/// are stored as <see cref="AuditLimits.Masked"/>, and how values are written.
/// </summary>
public static class AuditRules
{
    /// <summary>Records never written to the trail: the logs themselves, high-volume or short-lived rows and platform tables.</summary>
    public static readonly IReadOnlySet<string> SkippedRecords = new HashSet<string>(StringComparer.Ordinal)
    {
        "AuditLog", "LoginAuditLog", "FieldGpsPing", "Notification", "SentReminder", "OutboundEmail", "OutboundSms", "PushSubscription", "AttendancePunch", "RefreshToken", "PasswordResetToken",
        "Tenant", "TenantSubscription", "TenantModuleOverride", "SubscriptionPlan", "PlanModule", "Permission", "PlatformBroadcast",
    };

    private static readonly HashSet<string> NoiseFields = new(StringComparer.Ordinal)
    {
        "Id", "Uuid", "TenantId", "CreatedAt", "CreatedBy", "UpdatedAt", "UpdatedBy", "RowVersion", "ConcurrencyStamp",
    };

    private static readonly Dictionary<string, HashSet<string>> NoiseByRecord = new(StringComparer.Ordinal)
    {
        // Sign-ins run as the system and are not in the trail (the sign-in history has them). The lock and its count stay in, so a
        // person unlocking an account or setting a new password is recorded.
        ["User"] = new(StringComparer.Ordinal) { "LastLoginAt", "SecurityVersion" },
    };

    private static readonly string[] SecretParts = { "password", "token", "secret", "apikey", "salt" };

    private static readonly HashSet<string> SecretNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Hash", "PasswordHash", "Pan", "PanNumber", "Aadhaar", "AadhaarNumber", "AccountNumber", "BankAccountNumber", "Otp", "OtpCode", "FileKey", "KeyHash",
        "NationalId", "Uan", "EsicNumber", "BranchCode", "SwiftCode",
    };

    /// <summary>Whether a field is left out of the trail (keys, tenant and timestamps, sign-in counters).</summary>
    public static bool IsNoise(string record, string field) =>
        NoiseFields.Contains(field) || (NoiseByRecord.TryGetValue(record, out var fields) && fields.Contains(field));

    /// <summary>Whether a field holds a secret or an identity number, stored only as <see cref="AuditLimits.Masked"/>.</summary>
    public static bool IsSecret(string field)
    {
        if (SecretNames.Contains(field)) return true;
        var lower = field.ToLowerInvariant();
        return SecretParts.Any(lower.Contains);
    }

    /// <summary>A value as text: dates in ISO form, enums by name, numbers without culture, long text cut.</summary>
    public static string? Format(object? value)
    {
        var text = value switch
        {
            null => null,
            string s => s,
            DateTimeOffset d => d.ToString("O", CultureInfo.InvariantCulture),
            DateTime d => d.ToString("O", CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            bool b => b ? "true" : "false",
            Enum e => e.ToString(),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
        return text != null && text.Length > AuditLimits.MaxValueLength ? text[..AuditLimits.MaxValueLength] + "…" : text;
    }

    /// <summary>The stored value of a field: masked when secret and set, else formatted.</summary>
    public static string? Value(string field, object? value) =>
        value == null ? null : IsSecret(field) ? AuditLimits.Masked : Format(value);

    /// <summary>Field values as a JSON object, or null when there are none.</summary>
    public static string? Serialize(IReadOnlyDictionary<string, string?> values) =>
        values.Count == 0 ? null : JsonSerializer.Serialize(values);

    private static List<KeyValuePair<string, string?>> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return new() { new("value", json) };
            return doc.RootElement.EnumerateObject()
                .Select(p => new KeyValuePair<string, string?>(p.Name, p.Value.ValueKind switch
                {
                    JsonValueKind.Null => null,
                    JsonValueKind.String => p.Value.GetString(),
                    _ => p.Value.GetRawText(),
                }))
                .ToList();
        }
        catch (JsonException)
        {
            return new() { new("value", json) };
        }
    }

    /// <summary>The fields of an entry with their old and new values, in the order they were written.</summary>
    public static IReadOnlyList<AuditChange> Changes(string? oldJson, string? newJson)
    {
        var old = Read(oldJson);
        var now = Read(newJson);
        var oldMap = old.GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Value);
        var newMap = now.GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Value);
        return now.Select(p => p.Key).Concat(old.Select(p => p.Key)).Distinct()
            .Select(f => new AuditChange(f, oldMap.GetValueOrDefault(f), newMap.GetValueOrDefault(f)))
            .ToList();
    }
}
