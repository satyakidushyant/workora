using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="EmployeeRoster"/> to employee_rosters.</summary>
public class EmployeeRosterConfiguration : IEntityTypeConfiguration<EmployeeRoster>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<EmployeeRoster> builder)
    {
        builder.ToTable("employee_rosters");
        builder.HasKey(x => x.Id);

        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ShiftRoster).WithMany().HasForeignKey(x => x.ShiftRosterId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId });
        builder.HasIndex(x => new { x.CompanyId, x.ShiftRosterId });
        // The daily fill looks for active assignments filled short of the horizon.
        builder.HasIndex(x => new { x.IsActive, x.FilledUntil });
    }
}
