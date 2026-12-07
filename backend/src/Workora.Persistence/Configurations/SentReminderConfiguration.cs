using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="SentReminder"/>.</summary>
public class SentReminderConfiguration : IEntityTypeConfiguration<SentReminder>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SentReminder> builder)
    {
        builder.ToTable("sent_reminders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.Key).HasMaxLength(ReminderLimits.KeyMaxLength).IsRequired();

        // One reminder per subject and occasion; the run reads a company's kind for a few keys.
        builder.HasIndex(x => new { x.CompanyId, x.Kind, x.Key, x.SubjectId }).IsUnique();
    }
}
