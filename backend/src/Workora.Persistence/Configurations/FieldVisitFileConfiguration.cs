using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="FieldVisitFile"/>.</summary>
public class FieldVisitFileConfiguration : IEntityTypeConfiguration<FieldVisitFile>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FieldVisitFile> builder)
    {
        builder.ToTable("field_visit_files");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.FileKey).HasMaxLength(FieldLimits.FileKeyMaxLength).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(FieldLimits.ContentTypeMaxLength).IsRequired();
        builder.Property(x => x.SignedBy).HasMaxLength(FieldLimits.SignedByMaxLength);
        builder.Property(x => x.Latitude).HasPrecision(10, 8);
        builder.Property(x => x.Longitude).HasPrecision(11, 8);
        builder.HasIndex(x => x.FieldVisitId);
    }
}
