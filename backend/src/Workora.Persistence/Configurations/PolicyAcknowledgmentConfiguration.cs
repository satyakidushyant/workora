using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for <see cref="PolicyAcknowledgment"/>.
/// </summary>
public class PolicyAcknowledgmentConfiguration : IEntityTypeConfiguration<PolicyAcknowledgment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PolicyAcknowledgment> builder)
    {
        builder.ToTable("policy_acknowledgments");
        builder.HasKey(x => x.Id);

        // One acknowledgment per employee and version.
        builder.HasIndex(x => new { x.PolicyVersionId, x.EmployeeId }).IsUnique();
        builder.HasIndex(x => new { x.PolicyId, x.EmployeeId });

        builder.HasOne<Policy>()
            .WithMany()
            .HasForeignKey(x => x.PolicyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.PolicyVersion)
            .WithMany()
            .HasForeignKey(x => x.PolicyVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Acknowledgments are the compliance record; employees are never hard-deleted.
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
