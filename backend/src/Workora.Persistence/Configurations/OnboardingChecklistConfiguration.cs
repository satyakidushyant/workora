using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the <see cref="OnboardingChecklist"/> entity.
/// </summary>
public class OnboardingChecklistConfiguration : IEntityTypeConfiguration<OnboardingChecklist>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<OnboardingChecklist> builder)
    {
        builder.ToTable("onboarding_checklists");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.Owner).HasDefaultValue(Domain.Enums.OnboardingOwner.Hr);
        builder.Property(x => x.IsMandatory).IsRequired();
        builder.HasIndex(x => new { x.CompanyId, x.SortOrder });
    }
}
