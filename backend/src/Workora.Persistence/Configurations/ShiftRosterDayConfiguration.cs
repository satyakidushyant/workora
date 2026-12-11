using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="ShiftRosterDay"/> to shift_roster_days.</summary>
public class ShiftRosterDayConfiguration : IEntityTypeConfiguration<ShiftRosterDay>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<ShiftRosterDay> builder)
    {
        builder.ToTable("shift_roster_days");
        builder.HasKey(x => x.Id);
        builder.HasOne(x => x.Shift).WithMany().HasForeignKey(x => x.ShiftId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ShiftRosterId, x.DayIndex }).IsUnique();
    }
}
