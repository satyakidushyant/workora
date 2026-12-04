using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration of <see cref="EmployeeExit"/>.</summary>
public class EmployeeExitConfiguration : IEntityTypeConfiguration<EmployeeExit>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EmployeeExit> builder)
    {
        builder.ToTable("employee_exits");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(ExitLimits.ReasonMaxLength).IsRequired();
        builder.Property(x => x.SubmittedByName).HasMaxLength(ExitLimits.NameMaxLength).IsRequired();
        builder.Property(x => x.AcceptedByName).HasMaxLength(ExitLimits.NameMaxLength);
        builder.Property(x => x.HrNote).HasMaxLength(ExitLimits.ReasonMaxLength);
        builder.Property(x => x.ClosedByName).HasMaxLength(ExitLimits.NameMaxLength);
        builder.Ignore(x => x.IsOpen);

        // One exit in progress per employee; the list is read by company and status.
        builder.HasIndex(x => x.EmployeeId).IsUnique().HasFilter("status IN (1, 2) AND is_deleted = false").HasDatabaseName("ix_employee_exits_employee_id_open");
        builder.HasIndex(x => new { x.CompanyId, x.Status });

        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.EmployeeExitId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>EF Core configuration of <see cref="EmployeeExitItem"/>.</summary>
public class EmployeeExitItemConfiguration : IEntityTypeConfiguration<EmployeeExitItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EmployeeExitItem> builder)
    {
        builder.ToTable("employee_exit_items");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Area).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(ExitLimits.ItemTitleMaxLength).IsRequired();
        builder.Property(x => x.DoneByName).HasMaxLength(ExitLimits.NameMaxLength);
        builder.Property(x => x.Note).HasMaxLength(ExitLimits.ItemNoteMaxLength);
    }
}
