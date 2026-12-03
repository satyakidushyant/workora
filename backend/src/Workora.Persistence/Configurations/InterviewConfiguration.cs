using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for the <see cref="Interview"/> entity.
/// </summary>
public class InterviewConfiguration : IEntityTypeConfiguration<Interview>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<Interview> builder)
    {
        builder.ToTable("interviews");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Round).HasDefaultValue(1);
        builder.Property(x => x.LocationOrLink).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Feedback).HasMaxLength(2000);
        builder.HasIndex(x => new { x.InterviewerEmployeeId, x.Status });

        builder.HasOne(x => x.Interviewer)
            .WithMany()
            .HasForeignKey(x => x.InterviewerEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
