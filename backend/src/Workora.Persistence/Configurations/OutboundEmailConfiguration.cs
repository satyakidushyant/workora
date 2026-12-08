using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="OutboundEmail"/>.</summary>
public class OutboundEmailConfiguration : IEntityTypeConfiguration<OutboundEmail>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OutboundEmail> builder)
    {
        builder.ToTable("outbound_emails");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ToAddress).HasMaxLength(EmailLimits.AddressMaxLength).IsRequired();
        builder.Property(x => x.ToName).HasMaxLength(EmailLimits.NameMaxLength);
        builder.Property(x => x.FromName).HasMaxLength(EmailLimits.NameMaxLength).IsRequired();
        builder.Property(x => x.ReplyTo).HasMaxLength(EmailLimits.AddressMaxLength);
        builder.Property(x => x.Subject).HasMaxLength(EmailLimits.SubjectMaxLength).IsRequired();
        builder.Property(x => x.HtmlBody).IsRequired();
        builder.Property(x => x.TextBody).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(EmailLimits.ErrorMaxLength);
        builder.Ignore(x => x.IsPending);

        // The sender reads due pending emails; the log reads a company's newest.
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
        builder.HasIndex(x => new { x.CompanyId, x.QueuedAt });
    }
}
