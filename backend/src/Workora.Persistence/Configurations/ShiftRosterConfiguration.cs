using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="ShiftRoster"/> to shift_rosters.</summary>
public class ShiftRosterConfiguration : IEntityTypeConfiguration<ShiftRoster>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<ShiftRoster> builder)
    {
        builder.ToTable("shift_rosters");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(RosterLimits.NameMaxLength).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(RosterLimits.DescriptionMaxLength);
        builder.Ignore(x => x.ShiftIds);

        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Days).WithOne().HasForeignKey(x => x.ShiftRosterId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Days).UsePropertyAccessMode(PropertyAccessMode.Field);

        // A deleted roster frees its name.
        builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique().HasFilter("is_deleted = false");
    }
}
