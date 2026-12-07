using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="AssetRepair"/>.</summary>
public class AssetRepairConfiguration : IEntityTypeConfiguration<AssetRepair>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AssetRepair> builder)
    {
        builder.ToTable("asset_repairs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Issue).IsRequired().HasMaxLength(AssetRepairLimits.IssueMaxLength);
        builder.Property(x => x.Vendor).HasMaxLength(AssetRepairLimits.VendorMaxLength);
        builder.Property(x => x.ReturnNotes).HasMaxLength(AssetRepairLimits.NotesMaxLength);
        builder.Property(x => x.Cost).HasPrecision(18, 2);
        builder.Ignore(x => x.IsOpen);
        builder.HasIndex(x => new { x.AssetId, x.ReturnedDate });
        builder.HasIndex(x => new { x.TenantId, x.SentDate });
    }
}
