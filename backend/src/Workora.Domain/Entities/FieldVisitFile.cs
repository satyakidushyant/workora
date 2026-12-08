using Workora.Domain.Common;
using Workora.Domain.Enums;

namespace Workora.Domain.Entities;

/// <summary>
/// The client's signature or a photo on a field visit (FR-27.2). The file itself is in storage under <see cref="FileKey"/>.
/// </summary>
public class FieldVisitFile : TenantEntity, ICompanyScoped
{
    /// <summary>Gets the company the visit belongs to.</summary>
    public int CompanyId { get; private set; }

    /// <summary>Gets the visit.</summary>
    public int FieldVisitId { get; private set; }

    /// <summary>Gets the visit.</summary>
    public FieldVisit FieldVisit { get; private set; } = null!;

    /// <summary>Gets whether this is the signature or a photo.</summary>
    public FieldVisitFileKind Kind { get; private set; }

    /// <summary>Gets the storage key of the file.</summary>
    public string FileKey { get; private set; } = null!;

    /// <summary>Gets the MIME type, worked out from the file's bytes.</summary>
    public string ContentType { get; private set; } = null!;

    /// <summary>Gets the size in bytes.</summary>
    public long SizeBytes { get; private set; }

    /// <summary>Gets the name of the person who signed; only for a signature.</summary>
    public string? SignedBy { get; private set; }

    /// <summary>Gets when it was signed or taken.</summary>
    public DateTimeOffset TakenAt { get; private set; }

    /// <summary>Gets the latitude where it was taken, when the phone gave one.</summary>
    public decimal? Latitude { get; private set; }

    /// <summary>Gets the longitude where it was taken, when the phone gave one.</summary>
    public decimal? Longitude { get; private set; }

    private FieldVisitFile() { }

    /// <summary>A signature or photo for a visit.</summary>
    internal static FieldVisitFile Create(FieldVisit visit, FieldVisitFileKind kind, string fileKey, string contentType, long sizeBytes,
        string? signedBy, decimal? latitude, decimal? longitude, DateTimeOffset at) => new()
    {
        CompanyId = visit.CompanyId,
        FieldVisitId = visit.Id,
        FieldVisit = visit,
        Kind = kind,
        FileKey = fileKey,
        ContentType = contentType,
        SizeBytes = sizeBytes,
        SignedBy = kind == FieldVisitFileKind.Signature ? signedBy?.Trim() : null,
        TakenAt = at,
        Latitude = latitude,
        Longitude = longitude,
        IsActive = true
    };
}
