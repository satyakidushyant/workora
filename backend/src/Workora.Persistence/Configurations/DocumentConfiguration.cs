using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for <see cref="Document"/>.
/// </summary>
public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("documents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.FileKey).IsRequired().HasMaxLength(500);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(255);
        builder.Property(x => x.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.UploadedByName).HasMaxLength(200);
        builder.Property(x => x.ReviewedByName).HasMaxLength(200);
        builder.Property(x => x.RejectReason).HasMaxLength(500);

        builder.HasIndex(x => new { x.CompanyId, x.EmployeeId });
        builder.HasIndex(x => new { x.CompanyId, x.ExpiryDate });

        // Documents stay when an employee leaves; employees are never hard-deleted.
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
