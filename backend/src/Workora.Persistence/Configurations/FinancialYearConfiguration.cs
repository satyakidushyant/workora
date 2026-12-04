using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration of <see cref="FinancialYear"/>.</summary>
public class FinancialYearConfiguration : IEntityTypeConfiguration<FinancialYear>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FinancialYear> builder)
    {
        builder.ToTable("financial_years");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).HasMaxLength(FinancialYearLimits.MaxNameLength).IsRequired();
        builder.Property(e => e.StartDate).IsRequired();
        builder.Property(e => e.EndDate).IsRequired();
        builder.Property(e => e.IsCurrent).IsRequired();
        builder.Property(e => e.IsClosed).IsRequired();

        // Names are unique within a company, and a company has at most one current year (removed years excepted).
        builder.HasIndex(e => new { e.CompanyId, e.Name }).IsUnique().HasFilter("is_deleted = false");
        builder.HasIndex(e => e.CompanyId).IsUnique().HasFilter("is_current = true AND is_deleted = false")
            .HasDatabaseName("ix_financial_years_company_id_current");
        builder.HasIndex(e => new { e.CompanyId, e.StartDate });
    }
}
