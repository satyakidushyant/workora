using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="AuditArchive"/>: one archive per organization and month.</summary>
public class AuditArchiveConfiguration : IEntityTypeConfiguration<AuditArchive>
{
    /// <summary>Configures the table, columns and the unique month.</summary>
    public void Configure(EntityTypeBuilder<AuditArchive> builder)
    {
        builder.ToTable("audit_archives");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FilePath).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Sha256).IsRequired().HasMaxLength(64);
        builder.HasIndex(x => new { x.TenantId, x.PeriodYear, x.PeriodMonth }).IsUnique();
    }
}
