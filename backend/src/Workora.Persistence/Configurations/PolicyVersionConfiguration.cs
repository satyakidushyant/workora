using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for <see cref="PolicyVersion"/>.
/// </summary>
public class PolicyVersionConfiguration : IEntityTypeConfiguration<PolicyVersion>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PolicyVersion> builder)
    {
        builder.ToTable("policy_versions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Content).HasColumnType("text");
        builder.Property(x => x.FileKey).HasMaxLength(500);
        builder.Property(x => x.FileName).HasMaxLength(255);
        builder.Property(x => x.ContentType).HasMaxLength(100);
        builder.Property(x => x.ChangeNote).HasMaxLength(1000);
        builder.Property(x => x.PublishedByName).HasMaxLength(200);
        builder.Ignore(x => x.HasFile);
        builder.HasIndex(x => new { x.PolicyId, x.Number }).IsUnique();
    }
}
