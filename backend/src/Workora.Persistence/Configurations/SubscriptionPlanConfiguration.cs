using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the SubscriptionPlan entity.
/// </summary>
public class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
{
    /// <summary>
    /// Configures the entity mapping, key, properties, and table name for SubscriptionPlan.
    /// </summary>
    /// <param name="builder">The builder to configure the entity.</param>
    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("subscription_plans");

        builder.HasKey(sp => sp.Id);

        builder.Property(sp => sp.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(sp => sp.Description)
            .HasMaxLength(500);

        builder.Property(sp => sp.Price)
            .HasPrecision(18, 2);

        builder.Property(sp => sp.BillingCycle)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(sp => sp.Code)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(sp => sp.Code).IsUnique();

        builder.Property(sp => sp.MaxCompanies).HasDefaultValue(1);
        builder.Property(sp => sp.TrialDays).HasDefaultValue(14);
        builder.Property(sp => sp.IsPublic).HasDefaultValue(true);

        builder.HasMany(sp => sp.Modules)
            .WithOne()
            .HasForeignKey(m => m.PlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(sp => sp.Modules).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
