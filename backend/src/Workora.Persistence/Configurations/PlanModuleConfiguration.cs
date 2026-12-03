using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF configuration for <see cref="PlanModule"/>.
/// </summary>
public class PlanModuleConfiguration : IEntityTypeConfiguration<PlanModule>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlanModule> builder)
    {
        builder.ToTable("plan_modules");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.Uuid).IsUnique();
        builder.Property(x => x.ModuleCode).IsRequired().HasMaxLength(30);
        builder.HasIndex(x => new { x.PlanId, x.ModuleCode }).IsUnique();
    }
}
