using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration of <see cref="SalaryRevision"/>.</summary>
public class SalaryRevisionConfiguration : IEntityTypeConfiguration<SalaryRevision>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SalaryRevision> builder)
    {
        builder.ToTable("salary_revisions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.Value).HasPrecision(14, 2);
        builder.Property(x => x.CurrentSalary).HasPrecision(14, 2);
        builder.Property(x => x.NewSalary).HasPrecision(14, 2);
        builder.Property(x => x.Reason).HasMaxLength(SalaryRevisionLimits.ReasonMaxLength).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ProposedByName).HasMaxLength(SalaryRevisionLimits.NameMaxLength).IsRequired();
        builder.Property(x => x.HrReviewedByName).HasMaxLength(SalaryRevisionLimits.NameMaxLength);
        builder.Property(x => x.HrNote).HasMaxLength(SalaryRevisionLimits.NoteMaxLength);
        builder.Property(x => x.DecidedByName).HasMaxLength(SalaryRevisionLimits.NameMaxLength);
        builder.Property(x => x.DecisionNote).HasMaxLength(SalaryRevisionLimits.NoteMaxLength);
        builder.Ignore(x => x.IsPending);

        // The list is read by company and status; an employee's history by employee.
        builder.HasIndex(x => new { x.CompanyId, x.Status });
        builder.HasIndex(x => new { x.EmployeeId, x.EffectiveFrom });

        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CurrentStructure).WithMany().HasForeignKey(x => x.CurrentStructureId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.NewStructure).WithMany().HasForeignKey(x => x.NewStructureId).OnDelete(DeleteBehavior.Restrict);
    }
}
