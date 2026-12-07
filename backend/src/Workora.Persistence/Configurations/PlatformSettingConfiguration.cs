using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="PlatformSetting"/>: one row per setting key for the whole platform.</summary>
public class PlatformSettingConfiguration : IEntityTypeConfiguration<PlatformSetting>
{
    /// <summary>Configures the table, columns and the unique key.</summary>
    public void Configure(EntityTypeBuilder<PlatformSetting> builder)
    {
        builder.ToTable("platform_settings");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Key).IsRequired().HasMaxLength(100);
        builder.Property(s => s.Value).HasMaxLength(30);
        builder.HasIndex(s => s.Key).IsUnique();
    }
}
