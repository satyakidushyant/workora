using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.FieldTracking.DTOs;

/// <summary>The client's signature or a photo on a visit; the file is downloaded separately.</summary>
public sealed record FieldVisitFileDto(Guid Id, FieldVisitFileKind Kind, string ContentType, long SizeBytes, string? SignedBy, DateTimeOffset TakenAt,
    decimal? Latitude, decimal? Longitude)
{
    /// <summary>Maps a file.</summary>
    public static FieldVisitFileDto From(FieldVisitFile f) => new(f.Uuid, f.Kind, f.ContentType, f.SizeBytes, f.SignedBy, f.TakenAt, f.Latitude, f.Longitude);
}

/// <summary>A signature or photo opened for download.</summary>
public sealed record FieldVisitFileContent(Stream Content, string FileName, string ContentType) : Workora.Application.Common.Models.IFileContent;
