using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="AttendancePunch"/> to attendance_punches.</summary>
public class AttendancePunchConfiguration : IEntityTypeConfiguration<AttendancePunch>
{
    public void Configure(EntityTypeBuilder<AttendancePunch> builder)
    {
        builder.ToTable("attendance_punches");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EmployeeCode).HasMaxLength(AttendanceDeviceLimits.EmployeeCodeMaxLength).IsRequired();
        builder.Property(x => x.Source).IsRequired();
        builder.Property(x => x.Outcome).IsRequired();

        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Device).WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.SetNull);

        // The same person punching at the same second is one punch, however many devices or uploads send it.
        builder.HasIndex(x => new { x.CompanyId, x.EmployeeCode, x.PunchedAt }).IsUnique();
        builder.HasIndex(x => new { x.EmployeeId, x.AttendanceDate });
        builder.HasIndex(x => new { x.CompanyId, x.ReceivedAt });
        builder.HasIndex(x => x.DeviceId);
    }
}
