using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the <see cref="OnboardingItem"/> entity.
/// </summary>
public class OnboardingItemConfiguration : IEntityTypeConfiguration<OnboardingItem>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<OnboardingItem> builder)
    {
        builder.ToTable("onboarding_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.FileKey).HasMaxLength(500);
        builder.Property(x => x.FileName).HasMaxLength(255);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.Property(x => x.Note).HasMaxLength(500);
        builder.Property(x => x.CompletedByName).HasMaxLength(200);
        builder.Ignore(x => x.IsClosed);
        builder.Ignore(x => x.HasFile);

        builder.HasOne<OnboardingChecklist>()
            .WithMany()
            .HasForeignKey(x => x.ChecklistId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
