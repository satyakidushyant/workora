using Workora.Application.Common.Identifiers;
using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Payroll.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Payroll.Common;

/// <summary>
/// Puts the company and branch uuids on payroll DTOs (FR-AC.17): runs and structures keep int keys and have no company
/// navigation, so the uuids are looked up in one query per kind.
/// </summary>
public static class PayrollUuids
{
    /// <summary>Sets the company and branch uuids of a run.</summary>
    /// <param name="dto">The mapped run.</param>
    /// <param name="run">The run it was mapped from.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The run with its uuids.</returns>
    public static async Task<PayrollRunDto> WithUuidsAsync(this PayrollRunDto dto, PayrollRun run, IEntityIdResolver ids,
        CancellationToken cancellationToken)
    {
        var (companies, branches, approvers) = await LoadAsync([run], ids, cancellationToken);
        return dto with { CompanyId = companies.GetValueOrDefault(run.CompanyId), BranchId = Branch(run, branches), ApprovedBy = approvers.Of(run.ApprovedBy) };
    }

    /// <summary>Sets the company and branch uuids of a run with its payslips.</summary>
    /// <param name="dto">The mapped run.</param>
    /// <param name="run">The run it was mapped from.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The run with its uuids.</returns>
    public static async Task<PayrollRunDetailDto> WithUuidsAsync(this PayrollRunDetailDto dto, PayrollRun run, IEntityIdResolver ids,
        CancellationToken cancellationToken)
    {
        var (companies, branches, approvers) = await LoadAsync([run], ids, cancellationToken);
        // The payslips were mapped from the run's, in the same order.
        var payslips = run.Payslips.ToList();
        var employees = await ids.FindUuidsAsync<Employee>(payslips.Select(p => p.EmployeeId).Distinct().ToList(), cancellationToken);
        return dto with
        {
            CompanyId = companies.GetValueOrDefault(run.CompanyId),
            BranchId = Branch(run, branches),
            ApprovedBy = approvers.Of(run.ApprovedBy),
            Payslips = dto.Payslips.Select((p, i) => p with { PayrollRunId = run.Uuid, EmployeeId = employees.GetValueOrDefault(payslips[i].EmployeeId) }).ToList(),
        };
    }

    /// <summary>Sets the company and branch uuids of a page of runs.</summary>
    /// <param name="dtos">The mapped runs.</param>
    /// <param name="runs">The runs they were mapped from, in the same order.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The runs with their uuids.</returns>
    public static async Task<List<PayrollRunDto>> WithUuidsAsync(this IReadOnlyList<PayrollRunDto> dtos, IReadOnlyList<PayrollRun> runs,
        IEntityIdResolver ids, CancellationToken cancellationToken)
    {
        var (companies, branches, approvers) = await LoadAsync(runs, ids, cancellationToken);
        return dtos.Select((d, i) => d with { CompanyId = companies.GetValueOrDefault(runs[i].CompanyId), BranchId = Branch(runs[i], branches), ApprovedBy = approvers.Of(runs[i].ApprovedBy) })
            .ToList();
    }

    /// <summary>Sets the company uuid of a salary structure.</summary>
    /// <param name="dto">The mapped structure.</param>
    /// <param name="structure">The structure it was mapped from.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The structure with its company uuid.</returns>
    public static async Task<SalaryStructureDto> WithUuidsAsync(this SalaryStructureDto dto, SalaryStructure structure, IEntityIdResolver ids,
        CancellationToken cancellationToken) =>
        (await new[] { dto }.WithUuidsAsync([structure], ids, cancellationToken))[0];

    /// <summary>Sets the company uuid of salary structures.</summary>
    /// <param name="dtos">The mapped structures.</param>
    /// <param name="structures">The structures they were mapped from, in the same order.</param>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <returns>The structures with their company uuids.</returns>
    public static async Task<List<SalaryStructureDto>> WithUuidsAsync(this IReadOnlyList<SalaryStructureDto> dtos,
        IReadOnlyList<SalaryStructure> structures, IEntityIdResolver ids, CancellationToken cancellationToken)
    {
        var companies = await ids.FindUuidsAsync<Company>(structures.Select(s => s.CompanyId), cancellationToken);
        return dtos.Select((d, i) => d with
        {
            CompanyId = companies.GetValueOrDefault(structures[i].CompanyId),
            Components = d.Components.Select(p => p with { SalaryStructureId = structures[i].Uuid }).ToList(),
        }).ToList();
    }

    private static async Task<(IReadOnlyDictionary<int, Guid> Companies, IReadOnlyDictionary<int, Guid> Branches, IReadOnlyDictionary<int, Guid> Approvers)> LoadAsync(
        IReadOnlyCollection<PayrollRun> runs, IEntityIdResolver ids, CancellationToken cancellationToken)
    {
        var companies = await ids.FindUuidsAsync<Company>(runs.Select(r => r.CompanyId), cancellationToken);
        var branches = await ids.FindUuidsAsync<Branch>(runs.Where(r => r.BranchId.HasValue).Select(r => r.BranchId!.Value), cancellationToken);
        var approvers = await ids.FindUuidsAsync<User>(runs.Select(r => r.ApprovedBy).OfType<int>().Distinct().ToList(), cancellationToken);
        return (companies, branches, approvers);
    }

    private static Guid? Branch(PayrollRun run, IReadOnlyDictionary<int, Guid> branches) =>
        run.BranchId is int id && branches.TryGetValue(id, out var uuid) ? uuid : null;
}
