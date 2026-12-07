using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="Asset"/>.</summary>
public class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("assets");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.AssetTag).IsRequired().HasMaxLength(50);
        builder.Property(x => x.SerialNumber).HasMaxLength(100);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(100);
        builder.Property(x => x.PurchaseCost).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Ignore(x => x.CurrentAssignment);
        builder.Ignore(x => x.LastReturnedDate);
        builder.HasIndex(x => new { x.CompanyId, x.AssetTag }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.Status });
        builder.HasMany(x => x.Assignments)
            .WithOne(x => x.Asset)
            .HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Assignments).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(x => x.CurrentRepair);
        builder.Ignore(x => x.LastRepairReturnedDate);
        builder.Ignore(x => x.RepairCost);
        builder.HasMany(x => x.Repairs)
            .WithOne(x => x.Asset)
            .HasForeignKey(x => x.AssetId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Repairs).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
