using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for the <see cref="PayrollRun"/> entity.
/// </summary>
public class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.ToTable("payroll_runs");
        builder.HasKey(x => x.Id);

        // FR-28.1: a month is paid by one company-wide regular run or by one regular run per branch. Cancelled runs and off-cycle
        // adjustment runs are not limited. That a month is not run both ways is checked under the payroll month lock.
        builder.HasIndex(x => new { x.CompanyId, x.PeriodYear, x.PeriodMonth })
            .IsUnique().HasFilter("run_type = 1 AND status <> 5 AND branch_id IS NULL");
        builder.HasIndex(x => new { x.CompanyId, x.PeriodYear, x.PeriodMonth, x.BranchId })
            .IsUnique().HasFilter("run_type = 1 AND status <> 5 AND branch_id IS NOT NULL");
        builder.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.RunType).HasDefaultValue(PayrollRunType.Regular).HasSentinel(PayrollRunType.Regular);
        builder.Property(x => x.Reason).HasMaxLength(500);

        builder.Property(x => x.TotalGrossPay).HasPrecision(18, 2);
        builder.Property(x => x.TotalDeductions).HasPrecision(18, 2);
        builder.Property(x => x.TotalNetPay).HasPrecision(18, 2);

        builder.HasMany(x => x.Payslips)
            .WithOne(x => x.PayrollRun)
            .HasForeignKey(x => x.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);

    }
}
