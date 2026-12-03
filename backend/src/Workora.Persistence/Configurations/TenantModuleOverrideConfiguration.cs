using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF configuration for <see cref="TenantModuleOverride"/>.
/// </summary>
public class TenantModuleOverrideConfiguration : IEntityTypeConfiguration<TenantModuleOverride>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TenantModuleOverride> builder)
    {
        builder.ToTable("tenant_module_overrides");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.Uuid).IsUnique();
        builder.Property(x => x.ModuleCode).IsRequired().HasMaxLength(30);
        builder.HasIndex(x => new { x.TenantId, x.ModuleCode }).IsUnique();

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
