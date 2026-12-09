using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="PushSubscription"/> to push_subscriptions.</summary>
public class PushSubscriptionConfiguration : IEntityTypeConfiguration<PushSubscription>
{
    public void Configure(EntityTypeBuilder<PushSubscription> builder)
    {
        builder.ToTable("push_subscriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Endpoint).HasMaxLength(PushLimits.EndpointMaxLength).IsRequired();
        builder.Property(x => x.P256dh).HasMaxLength(PushLimits.KeyMaxLength).IsRequired();
        builder.Property(x => x.Auth).HasMaxLength(PushLimits.KeyMaxLength).IsRequired();
        builder.Property(x => x.Label).HasMaxLength(PushLimits.LabelMaxLength);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);

        // One row per person per browser; the sender reads a person's devices; a browser's address finds its rows.
        builder.HasIndex(x => new { x.UserId, x.Endpoint }).IsUnique();
        builder.HasIndex(x => x.Endpoint);
    }
}
