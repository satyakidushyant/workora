using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="PayrollRunApproval"/>.</summary>
public class PayrollRunApprovalConfiguration : IEntityTypeConfiguration<PayrollRunApproval>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PayrollRunApproval> builder)
    {
        builder.ToTable("payroll_run_approvals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).IsRequired();
        builder.Property(x => x.LevelName).HasMaxLength(PayrollApprovalLimits.NameMaxLength).IsRequired();
        builder.Property(x => x.Comment).HasMaxLength(PayrollApprovalLimits.ReasonMaxLength);
        builder.HasIndex(x => new { x.PayrollRunId, x.Round });

        builder.HasOne<PayrollRun>().WithMany().HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
