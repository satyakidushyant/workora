using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration of <see cref="Payhead"/>.</summary>
public class PayheadConfiguration : IEntityTypeConfiguration<Payhead>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Payhead> builder)
    {
        builder.ToTable("payheads");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Code).HasMaxLength(PayheadLimits.MaxCodeLength).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(PayheadLimits.MaxNameLength).IsRequired();
        builder.Property(e => e.Type).IsRequired();
        builder.Property(e => e.Category).IsRequired();
        builder.Property(e => e.CalculationType).IsRequired();
        builder.Property(e => e.Formula).HasMaxLength(PayFormulaLimits.MaxLength);
        builder.Property(e => e.DefaultValue).HasPrecision(14, 2);
        builder.Property(e => e.IsTaxable).IsRequired();

        // Codes are unique within a company (removed payheads excepted); the list is read by company.
        builder.HasIndex(e => new { e.CompanyId, e.Code }).IsUnique().HasFilter("is_deleted = false");
    }
}
