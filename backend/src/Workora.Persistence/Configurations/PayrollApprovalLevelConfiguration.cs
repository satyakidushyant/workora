using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="PayrollApprovalLevel"/>.</summary>
public class PayrollApprovalLevelConfiguration : IEntityTypeConfiguration<PayrollApprovalLevel>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PayrollApprovalLevel> builder)
    {
        builder.ToTable("payroll_approval_levels");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(PayrollApprovalLimits.NameMaxLength).IsRequired();

        // One level at each position of a company's chain.
        builder.HasIndex(x => new { x.CompanyId, x.Level }).IsUnique();

        // A role used by a level cannot be deleted (the role delete also says so first).
        builder.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}
