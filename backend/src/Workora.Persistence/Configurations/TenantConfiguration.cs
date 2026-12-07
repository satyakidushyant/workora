using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for the <see cref="Tenant"/> entity.
/// </summary>
public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.LegalName).HasMaxLength(200);
        builder.Property(x => x.PrimaryEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.CountryCode).IsRequired().HasMaxLength(2).HasDefaultValue("IN");
        builder.Property(x => x.TimeZone).IsRequired().HasMaxLength(64).HasDefaultValue("Asia/Kolkata");
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.SuspendedReason).HasMaxLength(1000);
        builder.Property(x => x.AuditKeepMonths).HasDefaultValue(Tenant.AuditKeepMonthsDefault);

        builder.HasIndex(x => x.Uuid).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique();

        builder.Navigation(x => x.Companies).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
