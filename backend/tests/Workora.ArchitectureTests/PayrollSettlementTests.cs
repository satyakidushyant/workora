using FluentAssertions;
using Workora.Domain.Entities;
using Xunit;

namespace Workora.ArchitectureTests;

/// <summary>Payroll settles a record once, even when someone else changes it at the same moment (NFR-CONC.1).</summary>
public class PayrollSettlementTests
{
    [Fact]
    public void Everything_payroll_settles_has_a_row_version()
    {
        using var db = TenancyArchitectureTests.CreateContext();
        // A record payroll settles points at the run that paid it, and points at none until then.
        var settled = db.Model.GetEntityTypes().Where(t => t.FindProperty("PayrollRunId")?.ClrType == typeof(int?)).ToList();

        settled.Select(t => t.ClrType).Should().Contain(new[] { typeof(ExpenseClaim), typeof(LoanEmiSchedule), typeof(OvertimeRequest), typeof(LeaveEncashment), typeof(SalaryArrear) });
        foreach (var type in settled)
        {
            // An instalment is only ever settled together with its loan, so the loan's version guards it.
            var guarded = type.ClrType == typeof(LoanEmiSchedule) ? db.Model.FindEntityType(typeof(LoanRecord))! : type;
            guarded.GetProperties().Should().Contain(p => p.IsConcurrencyToken, $"{guarded.ClrType.Name} is settled by payroll");
        }
    }
}
