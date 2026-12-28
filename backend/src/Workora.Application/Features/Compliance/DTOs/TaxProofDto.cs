using Workora.Domain.Enums;

namespace Workora.Application.Features.Compliance.DTOs;

/// <summary>A proof uploaded for a section of a tax declaration, and Finance's check of it (FR-29.5).</summary>
public record TaxProofDto(
    Guid Id,
    TaxProofSection Section,
    decimal Amount,
    string? Description,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt,
    TaxProofStatus Status,
    string? ReviewerComments,
    DateTimeOffset? ReviewedAt);
