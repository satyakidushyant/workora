using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>EF Core configuration for <see cref="EmailTemplate"/>.</summary>
public class EmailTemplateConfiguration : IEntityTypeConfiguration<EmailTemplate>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EmailTemplate> builder)
    {
        builder.ToTable("email_templates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).IsRequired();
        builder.Property(x => x.Subject).HasMaxLength(EmailLimits.TemplateSubjectMaxLength).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(EmailLimits.TemplateBodyMaxLength).IsRequired();

        // One wording per kind of email in a company.
        builder.HasIndex(x => new { x.CompanyId, x.Kind }).IsUnique();
    }
}
