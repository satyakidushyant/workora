using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="TaxDeclarationProof"/>.</summary>
public class TaxDeclarationProofConfiguration : IEntityTypeConfiguration<TaxDeclarationProof>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TaxDeclarationProof> builder)
    {
        builder.ToTable("tax_declaration_proofs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Section).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(TaxDeclarationLimits.ProofDescriptionMaxLength);
        builder.Property(x => x.FileKey).HasMaxLength(TaxDeclarationLimits.ProofFileKeyMaxLength).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(TaxDeclarationLimits.ProofFileNameMaxLength).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(TaxDeclarationLimits.ProofContentTypeMaxLength).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ReviewerComments).HasMaxLength(TaxDeclarationLimits.ProofCommentsMaxLength);
        builder.HasIndex(x => x.TaxDeclarationId);

        builder.HasOne(x => x.TaxDeclaration)
            .WithMany(d => d.Proofs)
            .HasForeignKey(x => x.TaxDeclarationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
