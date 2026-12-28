using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workora.Domain.Entities;

namespace Workora.Persistence.Configurations;

/// <summary>Maps <see cref="SalaryArrear"/>.</summary>
public class SalaryArrearConfiguration : IEntityTypeConfiguration<SalaryArrear>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SalaryArrear> builder)
    {
        builder.Property(x => x.Version).IsRowVersion();
        builder.ToTable("salary_arrears");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PaidDays).HasPrecision(5, 2);
        builder.Property(x => x.PaidGross).HasPrecision(18, 2);
        builder.Property(x => x.RevisedGross).HasPrecision(18, 2);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Ignore(x => x.Period);

        // What a run pays (unpaid ones of a company); a month's arrears; what a run paid.
        builder.HasIndex(x => new { x.CompanyId, x.PayrollRunId });
        builder.HasIndex(x => new { x.CompanyId, x.PeriodYear, x.PeriodMonth });
        builder.HasIndex(x => x.PayrollRunId);

        builder.HasOne<SalaryRevision>().WithMany(r => r.Arrears).HasForeignKey(x => x.SalaryRevisionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PayrollRun>().WithMany().HasForeignKey(x => x.PayrollRunId).OnDelete(DeleteBehavior.Restrict);
    }
}
