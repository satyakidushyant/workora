using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="Announcement"/> to announcements.</summary>
public class AnnouncementConfiguration : IEntityTypeConfiguration<Announcement>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<Announcement> builder)
    {
        builder.ToTable("announcements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(AnnouncementLimits.TitleMaxLength).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(AnnouncementLimits.BodyMaxLength).IsRequired();
        builder.Property(x => x.CreatedByName).HasMaxLength(AnnouncementLimits.AuthorNameMaxLength).IsRequired();

        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Uuid).IsUnique();

        // The current ones are found by company and start day.
        builder.HasIndex(x => new { x.CompanyId, x.StartsOn });
    }
}
