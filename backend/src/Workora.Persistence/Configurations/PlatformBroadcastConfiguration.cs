using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="PlatformBroadcast"/>: platform data, no tenant.</summary>
public class PlatformBroadcastConfiguration : IEntityTypeConfiguration<PlatformBroadcast>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlatformBroadcast> builder)
    {
        builder.ToTable("platform_broadcasts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(BroadcastLimits.TitleMaxLength);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(BroadcastLimits.MessageMaxLength);
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.TenantIds).IsRequired();
        builder.Property(x => x.SentByName).IsRequired().HasMaxLength(200);
        builder.HasIndex(x => x.SentAt);
    }
}

