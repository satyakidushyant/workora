using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;
using Workora.Shared.Constants.Domain;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for <see cref="ShiftSwap"/>.
/// </summary>
public class ShiftSwapConfiguration : IEntityTypeConfiguration<ShiftSwap>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ShiftSwap> builder)
    {
        builder.ToTable("shift_swaps");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(ShiftSwapLimits.ReasonMaxLength).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ColleagueNote).HasMaxLength(ShiftSwapLimits.NoteMaxLength);
        builder.Property(x => x.DecidedByName).HasMaxLength(ShiftSwapLimits.NameMaxLength);
        builder.Property(x => x.DecisionNote).HasMaxLength(ShiftSwapLimits.NoteMaxLength);
        builder.Ignore(x => x.IsOpen);

        // The list is read by company and status; open requests of a day by company and date.
        builder.HasIndex(x => new { x.CompanyId, x.Status });
        builder.HasIndex(x => new { x.CompanyId, x.SwapDate });

        builder.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Colleague).WithMany().HasForeignKey(x => x.ColleagueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RequesterShift).WithMany().HasForeignKey(x => x.RequesterShiftId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ColleagueShift).WithMany().HasForeignKey(x => x.ColleagueShiftId).OnDelete(DeleteBehavior.Restrict);
    }
}
