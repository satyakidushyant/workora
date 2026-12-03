using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common;

/// <summary>
/// Finds the employee record linked to the signed-in user.
/// </summary>
public interface ISelfServiceEmployeeResolver
{
    /// <summary>
    /// Returns the linked employee, or the reason there is none.
    /// </summary>
    Task<(Employee? Employee, ResponseMessage? Error)> ResolveAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the signed-in user's internal id, or 0.
    /// </summary>
    Task<int> CurrentUserIdAsync(CancellationToken cancellationToken);
}
