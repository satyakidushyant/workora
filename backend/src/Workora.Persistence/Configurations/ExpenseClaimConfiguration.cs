using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>
/// EF Core configuration for <see cref="ExpenseClaim"/>.
/// </summary>
public class ExpenseClaimConfiguration : IEntityTypeConfiguration<ExpenseClaim>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExpenseClaim> builder)
    {
        builder.Property(x => x.Version).IsRowVersion();
        builder.ToTable("expense_claims");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasPrecision(10, 2);
        builder.Property(x => x.MerchantName).HasMaxLength(150);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.ReceiptUrl).HasMaxLength(500);
        builder.Property(x => x.ReceiptFileName).HasMaxLength(255);
        builder.Property(x => x.ReceiptContentType).HasMaxLength(100);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Ignore(x => x.HasReceipt);

        builder.HasIndex(x => new { x.CompanyId, x.Status });
        builder.HasIndex(x => x.PayrollRunId);

        // One travel-allowance claim per person and month, unless it was rejected (FR-27.3). The filtered index cannot serve ordinary
        // lookups by person, so that index stays.
        builder.HasIndex(x => x.EmployeeId);
        builder.Property(x => x.TravelKm).HasPrecision(10, 1);
        builder.Property(x => x.TravelRatePerKm).HasPrecision(10, 2);
        builder.HasIndex(x => new { x.EmployeeId, x.TravelMonth }).IsUnique()
            .HasFilter("travel_month IS NOT NULL AND status <> 5")
            .HasDatabaseName("ux_expense_claims_employee_travel_month");

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
