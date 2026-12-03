using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="HelpdeskTicketComment"/>.</summary>
public class HelpdeskTicketCommentConfiguration : IEntityTypeConfiguration<HelpdeskTicketComment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HelpdeskTicketComment> builder)
    {
        builder.ToTable("helpdesk_ticket_comments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AuthorName).IsRequired().HasMaxLength(150).HasDefaultValue(string.Empty);
        builder.Property(x => x.Body).IsRequired().HasMaxLength(2000);
        builder.HasIndex(x => new { x.TicketId, x.CreatedAt });
    }
}
