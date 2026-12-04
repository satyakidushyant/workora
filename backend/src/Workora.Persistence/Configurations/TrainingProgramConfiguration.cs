using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for the <see cref="TrainingProgram"/> entity.
/// </summary>
public class TrainingProgramConfiguration : IEntityTypeConfiguration<TrainingProgram>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<TrainingProgram> builder)
    {
        builder.ToTable("training_programs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.TrainerName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Location).HasMaxLength(300);
        builder.Property(x => x.CancelReason).HasMaxLength(500);
        builder.Ignore(x => x.IsOpen);
        builder.Ignore(x => x.SeatsTaken);
        builder.Ignore(x => x.SeatsLeft);
        builder.Ignore(x => x.CompletedCount);
        builder.Ignore(x => x.AverageRating);
        builder.Ignore(x => x.FeedbackCount);
        builder.HasIndex(x => new { x.CompanyId, x.Status, x.StartDate });

        builder.HasMany(x => x.Enrollments)
            .WithOne(x => x.TrainingProgram)
            .HasForeignKey(x => x.TrainingProgramId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Enrollments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
