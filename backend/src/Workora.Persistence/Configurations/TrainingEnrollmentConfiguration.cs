using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the <see cref="TrainingEnrollment"/> entity.
/// </summary>
public class TrainingEnrollmentConfiguration : IEntityTypeConfiguration<TrainingEnrollment>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<TrainingEnrollment> builder)
    {
        builder.ToTable("training_enrollments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NominatedByName).HasMaxLength(200);
        builder.Property(x => x.Feedback).HasMaxLength(1000);
        // One row per employee and program; withdrawing and rejoining reuse it.
        builder.HasIndex(x => new { x.TrainingProgramId, x.EmployeeId }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
