using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="OutboundSms"/> to outbound_sms.</summary>
public class OutboundSmsConfiguration : IEntityTypeConfiguration<OutboundSms>
{
    public void Configure(EntityTypeBuilder<OutboundSms> builder)
    {
        builder.ToTable("outbound_sms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ToNumber).HasMaxLength(SmsLimits.NumberMaxLength).IsRequired();
        builder.Property(x => x.ToName).HasMaxLength(SmsLimits.NameMaxLength);
        builder.Property(x => x.Title).HasMaxLength(SmsLimits.TitleMaxLength).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(SmsLimits.BodyMaxLength).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(SmsLimits.ErrorMaxLength);
        builder.Ignore(x => x.IsPending);
        builder.Ignore(x => x.CanRetry);

        // The sender reads due pending texts; the log reads a company's newest.
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
        builder.HasIndex(x => new { x.CompanyId, x.QueuedAt });
    }
}
