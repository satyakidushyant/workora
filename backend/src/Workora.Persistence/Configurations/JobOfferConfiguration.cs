using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for the <see cref="JobOffer"/> entity.
/// </summary>
public class JobOfferConfiguration : IEntityTypeConfiguration<JobOffer>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<JobOffer> builder)
    {
        builder.ToTable("job_offers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Version).IsRowVersion();
        builder.Property(x => x.Letter).HasColumnName("letter_terms");
        builder.Property(x => x.OfferedSalary).HasPrecision(18, 2);
        builder.Property(x => x.TokenHash).HasMaxLength(128);
        builder.Property(x => x.DeclineReason).HasMaxLength(500);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Ignore(x => x.IsLive);
        builder.HasIndex(x => x.TokenHash).IsUnique().HasFilter("token_hash IS NOT NULL");

        builder.HasOne(x => x.Designation)
            .WithMany()
            .HasForeignKey(x => x.DesignationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
