using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for <see cref="LoginAuditLog"/>.
/// </summary>
public class LoginAuditLogConfiguration : IEntityTypeConfiguration<LoginAuditLog>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LoginAuditLog> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IpAddress).HasMaxLength(AuditLimits.MaxIpLength);
        builder.Property(x => x.UserAgent).HasMaxLength(AuditLimits.MaxUserAgentLength);
        builder.Property(x => x.Details).HasMaxLength(200);
        builder.HasIndex(x => x.Email);
        builder.HasIndex(x => new { x.TenantId, x.CreatedAt });
    }
}
