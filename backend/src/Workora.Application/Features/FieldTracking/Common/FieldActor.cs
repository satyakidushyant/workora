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
}
