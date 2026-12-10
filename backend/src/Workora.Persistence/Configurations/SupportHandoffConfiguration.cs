using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF mapping of <see cref="SupportHandoff"/>.</summary>
public class SupportHandoffConfiguration : IEntityTypeConfiguration<SupportHandoff>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SupportHandoff> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CodeHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(SupportLimits.ReasonMaxLength).IsRequired();
        builder.HasIndex(x => x.CodeHash).IsUnique();
        builder.HasIndex(x => x.ExpiresAt);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
