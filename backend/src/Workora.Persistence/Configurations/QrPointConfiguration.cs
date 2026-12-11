using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="QrPoint"/> to qr_points.</summary>
public class QrPointConfiguration : IEntityTypeConfiguration<QrPoint>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<QrPoint> builder)
    {
        builder.ToTable("qr_points");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(QrPointLimits.NameMaxLength).IsRequired();
        builder.Property(x => x.KeyPrefix).HasMaxLength(QrPointLimits.KeyPrefixLength).IsRequired();
        builder.Property(x => x.KeyHash).HasMaxLength(QrPointLimits.KeyHashLength).IsRequired();

        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        // A display key is found by its lookup part before the organization is known.
        builder.HasIndex(x => x.KeyPrefix).IsUnique();
        builder.HasIndex(x => x.Uuid).IsUnique();

        // A deleted point frees its name.
        builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique().HasFilter("is_deleted = false");
    }
}
