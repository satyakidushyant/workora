using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

public class TaxDeclarationConfiguration : IEntityTypeConfiguration<TaxDeclaration>
{
    public void Configure(EntityTypeBuilder<TaxDeclaration> builder)
    {
        builder.ToTable("tax_declarations");
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.EmployeeId, x.FinancialYearStart }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.FinancialYearStart, x.Status });

        builder.Property(x => x.Section80C).HasPrecision(18, 2);
        builder.Property(x => x.Section80D).HasPrecision(18, 2);
        builder.Property(x => x.RentPaidAnnual).HasPrecision(18, 2);
        builder.Property(x => x.HomeLoanInterest).HasPrecision(18, 2);
        builder.Property(x => x.OtherDeductions).HasPrecision(18, 2);
        builder.Property(x => x.PreviousEmployerIncome).HasPrecision(18, 2);
        builder.Property(x => x.PreviousEmployerTax).HasPrecision(18, 2);
        builder.Property(x => x.ReviewerComments).HasMaxLength(500);

        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
