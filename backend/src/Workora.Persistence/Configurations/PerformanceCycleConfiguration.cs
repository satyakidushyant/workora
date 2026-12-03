using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="PerformanceCycle"/>.</summary>
public class PerformanceCycleConfiguration : IEntityTypeConfiguration<PerformanceCycle>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PerformanceCycle> builder)
    {
        builder.ToTable("performance_cycles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Ignore(x => x.IsOpen);
        builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
    }
}
