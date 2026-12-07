using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for <see cref="WeeklyOffPolicy"/>.
/// </summary>
public class WeeklyOffPolicyConfiguration : IEntityTypeConfiguration<WeeklyOffPolicy>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WeeklyOffPolicy> builder)
    {
        builder.ToTable("weekly_off_policies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Days).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique().HasFilter("is_deleted = false");

        builder.HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
