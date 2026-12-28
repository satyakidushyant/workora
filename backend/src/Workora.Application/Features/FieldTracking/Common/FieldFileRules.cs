using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>Rules for visit signatures and photos: what the bytes are, and until when they may change.</summary>
public static class FieldFileRules
{
    /// <summary>Bytes read to tell the image type.</summary>
    public const int HeaderBytes = 12;

    /// <summary>The image type from the file's first bytes (PNG, JPEG or WEBP), or null for anything else.</summary>
    public static string? Sniff(ReadOnlySpan<byte> head)
    {
        if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ContentTypes.Png;
        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) return ContentTypes.Jpeg;
        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8)) return ContentTypes.Webp;
        return null;
    }

    /// <summary>Whether a file of this type may be the given kind: a signature is a PNG, a photo any of the three.</summary>
    public static bool Allowed(FieldVisitFileKind kind, string? contentType) =>
        contentType != null && (kind == FieldVisitFileKind.Photo || contentType == ContentTypes.Png);

    /// <summary>Whether the signature and photos may still change: while the visit is open, and on the (India) day of its check-out.</summary>
    public static bool CanChange(FieldVisit visit, DateTimeOffset now) =>
        visit.IsOpen || FieldDay.Today(visit.CheckOutTime!.Value) == FieldDay.Today(now);

    /// <summary>The name a file is downloaded under: the employee's code, the visit's day and, for a photo, its place among the photos.</summary>
    public static string FileName(FieldVisit visit, FieldVisitFile file)
    {
        var photo = visit.Files.Count(f => f.Kind == FieldVisitFileKind.Photo && f.Id <= file.Id);
        return $"visit-{visit.Employee.EmployeeCode}-{FieldDay.DateOf(visit.CheckInTime):yyyy-MM-dd}-"
            + $"{(file.Kind == FieldVisitFileKind.Signature ? "signature" : $"photo-{photo}")}{Extension(file.ContentType)}";
    }

    private static string Extension(string contentType) => contentType switch
    {
        ContentTypes.Jpeg => ".jpg",
        ContentTypes.Webp => ".webp",
        _ => ".png"
    };
}
