using Workora.Domain.Enums;

namespace Workora.Application.Features.Payheads.Common;

/// <summary>The usual Indian payheads every new company starts with (FR-23.4). The statutory codes are the ones compliance reads.</summary>
public static class PayheadDefaults
{
    /// <summary>The usual payheads.</summary>
    public static readonly IReadOnlyList<PayheadFields> All = new[]
    {
        new PayheadFields("HRA", "House rent allowance", ComponentType.Earning, PayheadCategory.Fixed, CalculationType.PercentageOfBasic, 40m, true, IsEsiWage: true),
        new PayheadFields("CONVEYANCE", "Conveyance allowance", ComponentType.Earning, PayheadCategory.Fixed, CalculationType.Fixed, 1600m, true, IsEsiWage: true),
        new PayheadFields("MEDICAL", "Medical allowance", ComponentType.Earning, PayheadCategory.Fixed, CalculationType.Fixed, 1250m, true, IsEsiWage: true),
        new PayheadFields("SPECIAL", "Special allowance", ComponentType.Earning, PayheadCategory.Fixed, CalculationType.Fixed, 0m, true, IsEsiWage: true),
        new PayheadFields("BONUS", "Bonus", ComponentType.Earning, PayheadCategory.Variable, CalculationType.Fixed, 0m, true, IsEsiWage: true),
        new PayheadFields("LTA", "Leave travel allowance", ComponentType.Earning, PayheadCategory.Reimbursement, CalculationType.Fixed, 0m, false),
        new PayheadFields("PF", "Provident fund", ComponentType.Deduction, PayheadCategory.Statutory, CalculationType.PercentageOfBasic, 12m, false),
        new PayheadFields("ESI", "Employee state insurance", ComponentType.Deduction, PayheadCategory.Statutory, CalculationType.PercentageOfGross, 0.75m, false),
        new PayheadFields("PT", "Professional tax", ComponentType.Deduction, PayheadCategory.Statutory, CalculationType.Fixed, 200m, false),
        new PayheadFields("TDS", "Income tax (TDS)", ComponentType.Deduction, PayheadCategory.Statutory, CalculationType.Fixed, 0m, false),
    };
}
