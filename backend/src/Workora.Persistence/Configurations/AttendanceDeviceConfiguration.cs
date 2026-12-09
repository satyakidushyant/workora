using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="AttendanceDevice"/> to attendance_devices.</summary>
public class AttendanceDeviceConfiguration : IEntityTypeConfiguration<AttendanceDevice>
{
    public void Configure(EntityTypeBuilder<AttendanceDevice> builder)
    {
        builder.ToTable("attendance_devices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(AttendanceDeviceLimits.NameMaxLength).IsRequired();
        builder.Property(x => x.SerialNumber).HasMaxLength(AttendanceDeviceLimits.SerialMaxLength);
        builder.Property(x => x.KeyPrefix).HasMaxLength(AttendanceDeviceLimits.KeyPrefixLength).IsRequired();
        builder.Property(x => x.KeyHash).HasMaxLength(AttendanceDeviceLimits.KeyHashLength).IsRequired();

        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.SetNull);

        // A key is found by its lookup part before the organization is known.
        builder.HasIndex(x => x.KeyPrefix).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
    }
}
