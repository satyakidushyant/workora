using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="PerformanceCycle"/>.</summary>
public class PerformanceCycleConfiguration : IEntityTypeConfiguration<PerformanceCycle>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PerformanceCycle> builder)
    {
        builder.ToTable("performance_cycles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Ignore(x => x.IsOpen);
        builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
    }
}

/// <summary>Maps <see cref="Appraisal"/>.</summary>
public class AppraisalConfiguration : IEntityTypeConfiguration<Appraisal>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Appraisal> builder)
    {
        builder.ToTable("appraisals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SelfReviewComments).HasMaxLength(4000);
        builder.Property(x => x.ManagerReviewComments).HasMaxLength(4000);
        builder.Property(x => x.FinalComments).HasMaxLength(4000);
        builder.Property(x => x.ManagerReviewedByName).HasMaxLength(150);
        builder.Property(x => x.FinalizedByName).HasMaxLength(150);
        builder.HasIndex(x => new { x.CycleId, x.EmployeeId }).IsUnique();
        builder.HasIndex(x => new { x.ReviewerEmployeeId, x.Status });
        builder.HasIndex(x => new { x.CompanyId, x.Status });

        builder.HasOne(x => x.Cycle)
            .WithMany()
            .HasForeignKey(x => x.CycleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Reviewer)
            .WithMany()
            .HasForeignKey(x => x.ReviewerEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
