using Workora.Application.Common.Interfaces;
using Workora.Application.Features.Employees.DTOs;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Employees.Common;

/// <summary>
/// Fills the department, designation and branch uuids of employment-history DTOs (FR-AC.17). A history row keeps only the
/// int keys, so they are looked up in one batched query per kind.
/// </summary>
public static class EmploymentHistoryUuids
{
    /// <summary>Sets the uuids on each DTO from the matching row (same order).</summary>
    /// <param name="ids">The uuid resolver.</param>
    /// <param name="rows">The history rows.</param>
    /// <param name="dtos">The DTOs mapped from <paramref name="rows"/>, in the same order.</param>
    /// <param name="cancellationToken">Cancels the lookups.</param>
    /// <returns>A task.</returns>
    public static async Task FillAsync(IEntityIdResolver ids, IReadOnlyList<EmployeeEmploymentHistory> rows, IReadOnlyList<EmploymentHistoryDto> dtos,
        CancellationToken cancellationToken)
    {
        var departments = await ids.FindUuidsAsync<Department>(Keys(rows.Select(r => r.PreviousDepartmentId).Concat(rows.Select(r => r.NewDepartmentId))), cancellationToken);
        var designations = await ids.FindUuidsAsync<Designation>(Keys(rows.Select(r => r.PreviousDesignationId).Concat(rows.Select(r => r.NewDesignationId))), cancellationToken);
        var branches = await ids.FindUuidsAsync<Branch>(Keys(rows.Select(r => r.PreviousBranchId).Concat(rows.Select(r => r.NewBranchId))), cancellationToken);
        for (var i = 0; i < rows.Count && i < dtos.Count; i++)
        {
            var row = rows[i];
            var dto = dtos[i];
            dto.PreviousDepartmentId = Find(departments, row.PreviousDepartmentId);
            dto.NewDepartmentId = Find(departments, row.NewDepartmentId);
            dto.PreviousDesignationId = Find(designations, row.PreviousDesignationId);
            dto.NewDesignationId = Find(designations, row.NewDesignationId);
            dto.PreviousBranchId = Find(branches, row.PreviousBranchId);
            dto.NewBranchId = Find(branches, row.NewBranchId);
        }
    }

    /// <summary>The rows with the newest first; rows of the same day in the reverse of the order they were written.</summary>
    /// <param name="rows">The history rows.</param>
    /// <returns>The ordered rows.</returns>
    public static List<EmployeeEmploymentHistory> NewestFirst(IEnumerable<EmployeeEmploymentHistory> rows) =>
        rows.OrderByDescending(r => r.EffectiveDate).ThenByDescending(r => r.Id).ToList();

    private static IEnumerable<int> Keys(IEnumerable<int?> ids) => ids.Where(i => i.HasValue).Select(i => i!.Value);

    private static Guid? Find(IReadOnlyDictionary<int, Guid> uuids, int? id) =>
        id.HasValue && uuids.TryGetValue(id.Value, out var uuid) ? uuid : null;
}
