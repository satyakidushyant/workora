using Workora.Domain.Entities;

namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>
/// Who is looking at field work. <c>field.manage</c> sees everyone in the company; <c>field.view</c> sees their direct reports;
/// everyone sees their own.
/// </summary>
public sealed record FieldActor(int? EmployeeId, bool CanManage, bool CanView)
{
    /// <summary>Whether this person's field work is visible to the actor.</summary>
    public bool CanSee(Employee employee) =>
        CanManage || employee.Id == EmployeeId || (CanView && EmployeeId.HasValue && employee.ManagerId == EmployeeId);

    /// <summary>
    /// The scope of lists: everyone (<c>Allowed</c> with no manager), a manager's direct reports, or nothing.
    /// </summary>
    public (bool Allowed, int? ManagerId) ListScope() =>
        CanManage ? (true, null) : CanView && EmployeeId.HasValue ? (true, EmployeeId) : (false, null);
}

/// <summary>Works out the signed-in user as a <see cref="FieldActor"/>.</summary>
public interface IFieldActorResolver
{
    /// <summary>The signed-in user as a field actor.</summary>
    Task<FieldActor> ResolveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The signed-in user as a field actor in each of <paramref name="companyIds"/> (FR-27.4): the same permissions, with the
    /// user's own employee record in that company (null when they have none there), so "my direct reports" is per company.
    /// </summary>
    /// <param name="companyIds">The companies, normally every company the caller may use.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The actor per company.</returns>
    Task<IReadOnlyDictionary<int, FieldActor>> ResolveForCompaniesAsync(IReadOnlyCollection<int> companyIds, CancellationToken cancellationToken);
}
