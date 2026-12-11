using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for the <see cref="AttendanceRecord"/> entity.
/// </summary>
public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    /// <summary>
    /// Configures the entity properties, constraints, and relationships.
    /// </summary>
    /// <param name="builder">The entity type builder.</param>
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("attendance_records");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.EmployeeId, x.AttendanceDate }).IsUnique();

        builder.Property(x => x.WorkingHours).HasPrecision(5, 2);
        builder.Property(x => x.OvertimeHours).HasPrecision(5, 2);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.Property(x => x.CheckInLatitude).HasPrecision(10, 8);
        builder.Property(x => x.CheckInLongitude).HasPrecision(11, 8);
        builder.Property(x => x.CheckOutLatitude).HasPrecision(10, 8);
        builder.Property(x => x.CheckOutLongitude).HasPrecision(11, 8);
        builder.Property(x => x.CheckInSelfieKey).HasMaxLength(500);
        builder.Property(x => x.CheckOutSelfieKey).HasMaxLength(500);
        builder.Property(x => x.CheckInSelfieType).HasMaxLength(50);
        builder.Property(x => x.CheckOutSelfieType).HasMaxLength(50);

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Shift)
            .WithMany()
            .HasForeignKey(x => x.ShiftId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.Corrections)
            .WithOne(x => x.AttendanceRecord)
            .HasForeignKey(x => x.AttendanceRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        // QR points are turned off, never deleted, so a record keeps the point it was scanned at.
        builder.HasOne<QrPoint>()
            .WithMany()
            .HasForeignKey(x => x.CheckInQrPointId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<QrPoint>()
            .WithMany()
            .HasForeignKey(x => x.CheckOutQrPointId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}
