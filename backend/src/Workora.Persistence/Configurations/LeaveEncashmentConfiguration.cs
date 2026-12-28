using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="LeaveEncashment"/>.</summary>
public class LeaveEncashmentConfiguration : IEntityTypeConfiguration<LeaveEncashment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LeaveEncashment> builder)
    {
        builder.Property(x => x.Version).IsRowVersion();
        builder.ToTable("leave_encashments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Days).HasPrecision(5, 2);
        builder.Property(x => x.Reason).HasMaxLength(LeaveEncashmentLimits.ReasonMaxLength);
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.DecidedByName).HasMaxLength(LeaveEncashmentLimits.NameMaxLength);
        builder.Property(x => x.DecisionNote).HasMaxLength(LeaveEncashmentLimits.NoteMaxLength);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Ignore(x => x.IsPending);

        // The list by company and status; an employee's standing requests of a year; what a run paid.
        builder.HasIndex(x => new { x.CompanyId, x.Status });
        builder.HasIndex(x => new { x.EmployeeId, x.Year });
        builder.HasIndex(x => x.PayrollRunId);

        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LeaveType).WithMany().HasForeignKey(x => x.LeaveTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PayrollRun>().WithMany().HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Restrict);
    }
}
