using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for <see cref="Policy"/>.
/// </summary>
public class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable("policies");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Summary).HasMaxLength(1000);
        builder.Ignore(x => x.Current);
        builder.Ignore(x => x.Draft);
        builder.HasIndex(x => new { x.CompanyId, x.Status });

        builder.HasMany(x => x.Versions)
            .WithOne(x => x.Policy)
            .HasForeignKey(x => x.PolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
