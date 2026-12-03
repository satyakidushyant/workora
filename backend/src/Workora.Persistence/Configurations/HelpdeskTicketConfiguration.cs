using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="HelpdeskTicket"/>.</summary>
public class HelpdeskTicketConfiguration : IEntityTypeConfiguration<HelpdeskTicket>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<HelpdeskTicket> builder)
    {
        builder.ToTable("helpdesk_tickets");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TicketNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.ResolutionNotes).HasMaxLength(2000);
        builder.Ignore(x => x.IsOpen);
        builder.HasIndex(x => new { x.CompanyId, x.TicketNumber }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.Status });
        builder.HasIndex(x => new { x.AssignedToEmployeeId, x.Status });
        builder.HasOne(x => x.RaisedByEmployee)
            .WithMany()
            .HasForeignKey(x => x.RaisedByEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.AssignedToEmployee)
            .WithMany()
            .HasForeignKey(x => x.AssignedToEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Comments)
            .WithOne()
            .HasForeignKey(x => x.TicketId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Comments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
