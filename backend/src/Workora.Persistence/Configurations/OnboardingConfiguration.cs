using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the <see cref="Onboarding"/> entity.
/// </summary>
public class OnboardingConfiguration : IEntityTypeConfiguration<Onboarding>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<Onboarding> builder)
    {
        builder.ToTable("onboardings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CancelReason).HasMaxLength(500);
        builder.Ignore(x => x.IsOpen);
        builder.Ignore(x => x.ClosedCount);
        builder.Ignore(x => x.ToCheckCount);
        builder.Ignore(x => x.NextDueDate);
        builder.HasIndex(x => new { x.CompanyId, x.Status });
        // One onboarding per employee that is not cancelled (3).
        builder.HasIndex(x => x.EmployeeId).IsUnique().HasFilter("status <> 3");

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.OnboardingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
