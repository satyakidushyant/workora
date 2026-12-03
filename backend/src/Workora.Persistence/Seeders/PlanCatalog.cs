using Workora.Shared.Constants.Authorization;

namespace Workora.Persistence.Seeders;

/// <summary>
/// Default modules and limits of the seeded plans (TechnicalDocument.md §6.5).
/// </summary>
internal static class PlanCatalog
{
    /// <summary>Starter: core HR, attendance, leave and basic payroll.</summary>
    public static readonly IReadOnlyList<string> Starter = ModuleCodes.Core.Concat(new[]
    {
        ModuleCodes.Lifecycle, ModuleCodes.Attendance, ModuleCodes.Regularization, ModuleCodes.Shifts,
        ModuleCodes.LeaveTypes, ModuleCodes.LeaveManagement, ModuleCodes.SalaryStructure, ModuleCodes.Payroll,
        ModuleCodes.Documents, ModuleCodes.Policies
    }).ToList();

    /// <summary>Growth (Professional): Starter plus hiring, finance add-ons, compliance and tasks.</summary>
    public static readonly IReadOnlyList<string> Growth = Starter.Concat(new[]
    {
        ModuleCodes.Recruitment, ModuleCodes.Onboarding, ModuleCodes.Overtime, ModuleCodes.SalaryRevision,
        ModuleCodes.Loans, ModuleCodes.Expenses, ModuleCodes.Compliance, ModuleCodes.Tasks
    }).ToList();

    /// <summary>Enterprise: every module.</summary>
    public static readonly IReadOnlyList<string> Enterprise = ModuleCodes.All;

    /// <summary>Returns the modules, company limit and trial days for a seeded plan code.</summary>
    public static (IReadOnlyList<string> Modules, int MaxCompanies, int TrialDays) For(string code) => code switch
    {
        "STARTER" => (Starter, 1, 14),
        "GROWTH" => (Growth, 3, 14),
        "ENTERPRISE" => (Enterprise, 10, 30),
        _ => (Enterprise, 100, 0)
    };
}
