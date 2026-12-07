using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="SavedReport"/>.</summary>
public class SavedReportConfiguration : IEntityTypeConfiguration<SavedReport>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SavedReport> builder)
    {
        builder.ToTable("saved_reports");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(SavedReport.NameMaxLength).IsRequired();
        builder.Property(x => x.Dataset).HasMaxLength(SavedReport.DatasetMaxLength).IsRequired();
        builder.Property(x => x.Definition).HasColumnType("jsonb").IsRequired();

        // A company's reports, mine and shared; an owner's names.
        builder.HasIndex(x => new { x.CompanyId, x.OwnerUserId });
        builder.HasIndex(x => new { x.CompanyId, x.IsShared });

        builder.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
