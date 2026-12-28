using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;

namespace Workora.Application.Features.Departments.Common;

/// <summary>Reads the uuids of department heads in one batch (FR-AC.17); a department holds only the head's key.</summary>
public static class DepartmentHeads
{
    /// <summary>The uuids of the heads of these departments and their sub-departments, by employee key.</summary>
    /// <param name="ids">The uuid/id resolver.</param>
    /// <param name="departments">The departments.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The uuids; a head the caller may not see is missing.</returns>
    public static Task<IReadOnlyDictionary<int, Guid>> HeadUuidsAsync(this IEntityIdResolver ids, IEnumerable<Department> departments,
        CancellationToken cancellationToken) =>
        ids.FindUuidsAsync<Employee>(
            departments.SelectMany(d => d.SubDepartments.Select(s => s.HeadEmployeeId).Append(d.HeadEmployeeId)).OfType<int>().Distinct().ToList(),
            cancellationToken);
}
