using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for <see cref="FieldVisit"/>.
/// </summary>
public class FieldVisitConfiguration : IEntityTypeConfiguration<FieldVisit>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FieldVisit> builder)
    {
        builder.ToTable("field_visits");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ClientName).HasMaxLength(FieldLimits.ClientNameMaxLength);
        builder.Property(x => x.VisitPurpose).HasMaxLength(FieldLimits.PurposeMaxLength);
        builder.Property(x => x.CheckInAddress).HasMaxLength(FieldLimits.AddressMaxLength);
        builder.Property(x => x.CheckInLatitude).HasPrecision(10, 8);
        builder.Property(x => x.CheckInLongitude).HasPrecision(11, 8);
        builder.Property(x => x.CheckOutLatitude).HasPrecision(10, 8);
        builder.Property(x => x.CheckOutLongitude).HasPrecision(11, 8);
        builder.Property(x => x.DistanceTraveledKm).HasPrecision(6, 2);
        builder.Property(x => x.MeetingNotes).HasMaxLength(FieldLimits.NotesMaxLength);
        builder.Property(x => x.SignatureUrl).HasMaxLength(500);
        builder.Ignore(x => x.IsOpen);
        builder.Ignore(x => x.Signature);
        builder.Ignore(x => x.PhotoCount);
        builder.HasIndex(x => new { x.CompanyId, x.CheckInTime });
        builder.HasIndex(x => new { x.EmployeeId, x.CheckInTime });

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Files)
            .WithOne(x => x.FieldVisit)
            .HasForeignKey(x => x.FieldVisitId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Files).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
