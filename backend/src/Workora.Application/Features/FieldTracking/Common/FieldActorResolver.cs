using Workora.Application.Common;
using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Authorization;

namespace Workora.Application.Features.FieldTracking.Common;

/// <summary>Works out the signed-in user as a <see cref="FieldActor"/>.</summary>
public sealed class FieldActorResolver : IFieldActorResolver
{
    private readonly ISelfServiceEmployeeResolver _self;
    private readonly ICurrentUserService _currentUser;
    private readonly IEmployeeRepository _employees;

    /// <summary>Initializes a new instance of the <see cref="FieldActorResolver"/> class.</summary>
    /// <param name="self">Finds the signed-in user's employee record.</param>
    /// <param name="currentUser">The signed-in user's permissions.</param>
    /// <param name="employees">Employees, for the user's records in other companies.</param>
    public FieldActorResolver(ISelfServiceEmployeeResolver self, ICurrentUserService currentUser, IEmployeeRepository employees)
    {
        _self = self;
        _currentUser = currentUser;
        _employees = employees;
    }

    /// <inheritdoc />
    public async Task<FieldActor> ResolveAsync(CancellationToken cancellationToken)
    {
        var (employee, _) = await _self.ResolveAsync(cancellationToken);
        return new FieldActor(employee?.Id, _currentUser.HasPermission(PolicyNames.Field.Manage), _currentUser.HasPermission(PolicyNames.Field.View));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, FieldActor>> ResolveForCompaniesAsync(IReadOnlyCollection<int> companyIds,
        CancellationToken cancellationToken)
    {
        var userId = await _self.CurrentUserIdAsync(cancellationToken);
        var mine = userId > 0 ? await _employees.GetAllByUserIdAsync(userId, cancellationToken) : Array.Empty<Employee>();
        var canManage = _currentUser.HasPermission(PolicyNames.Field.Manage);
        var canView = _currentUser.HasPermission(PolicyNames.Field.View);
        return companyIds.Distinct().ToDictionary(id => id, id =>
        {
            // The record still in work there, else the latest one (someone who moved away keeps no reports there).
            var employee = mine.Where(e => e.CompanyId == id)
                .OrderBy(e => e.EmploymentStatus is EmploymentStatus.Resigned or EmploymentStatus.Terminated)
                .ThenByDescending(e => e.HireDate)
                .FirstOrDefault();
            return new FieldActor(employee?.Id, canManage, canView);
        });
    }
}
