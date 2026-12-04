using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for <see cref="AuditLog"/>.
/// </summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(100);
        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.ActorEmail).HasMaxLength(255);
        builder.Property(x => x.IpAddress).HasMaxLength(AuditLimits.MaxIpLength);
        builder.Property(x => x.UserAgent).HasMaxLength(AuditLimits.MaxUserAgentLength);
        builder.HasIndex(x => x.Timestamp);
        builder.HasIndex(x => x.EntityName);
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => new { x.TenantId, x.Timestamp });
        builder.HasIndex(x => new { x.TenantId, x.EntityName, x.EntityId });
    }
}
