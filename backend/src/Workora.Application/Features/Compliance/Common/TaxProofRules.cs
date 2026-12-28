using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Infrastructure;

namespace Workora.Application.Features.Compliance.Common;

/// <summary>Rules for tax-declaration proofs (FR-29.5): what the file is and what each section adds up to.</summary>
public static class TaxProofRules
{
    /// <summary>Bytes read to tell the file type.</summary>
    public const int HeaderBytes = 8;

    /// <summary>Sections in the order they are shown.</summary>
    public static readonly IReadOnlyList<TaxProofSection> Sections = Enum.GetValues<TaxProofSection>();

    /// <summary>The file type from its first bytes (PDF, PNG or JPEG), or null for anything else.</summary>
    public static string? Sniff(ReadOnlySpan<byte> head)
    {
        if (head.Length >= 5 && head[..5].SequenceEqual("%PDF-"u8)) return ContentTypes.Pdf;
        if (head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ContentTypes.Png;
        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF) return ContentTypes.Jpeg;
        return null;
    }

    /// <summary>The section's name as people say it.</summary>
    public static string Name(TaxProofSection section) => section switch
    {
        TaxProofSection.Section80C => "Section 80C",
        TaxProofSection.Section80D => "Section 80D",
        TaxProofSection.Rent => "rent",
        TaxProofSection.HomeLoanInterest => "home loan interest",
        _ => "other deductions"
    };

    /// <summary>The name a proof is downloaded under: "proof-3f2a9c1e-section-80c.pdf", with the start of its uuid.</summary>
    public static string DownloadName(TaxDeclarationProof proof) =>
        $"proof-{proof.Uuid.ToString("N")[..8]}-{Name(proof.Section).ToLowerInvariant().Replace(' ', '-')}{Extension(proof.ContentType)}";

    /// <summary>Each section with what was declared, verified, still to check and allowed for tax.</summary>
    public static IReadOnlyList<(TaxProofSection Section, decimal Declared, decimal Verified, decimal Pending, decimal Allowed)> Summary(TaxDeclaration d) =>
        Sections.Select(s => (s, d.DeclaredFor(s), d.ProvenFor(s),
            d.Proofs.Where(p => p.Section == s && p.Status == TaxProofStatus.Pending).Sum(p => p.Amount), d.AllowedFor(s))).ToList();

    private static string Extension(string contentType) => contentType switch
    {
        ContentTypes.Pdf => ".pdf",
        ContentTypes.Jpeg => ".jpg",
        _ => ".png"
    };
}
