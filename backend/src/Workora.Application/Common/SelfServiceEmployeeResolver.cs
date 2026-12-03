using Workora.Application.Common.Interfaces;
using Workora.Domain.Entities;
using Workora.Domain.Enums;
using Workora.Domain.Interfaces;

namespace Workora.Application.Common;

/// <summary>
/// Finds the employee record linked to the signed-in user.
/// </summary>
public sealed class SelfServiceEmployeeResolver : ISelfServiceEmployeeResolver
{
    private readonly ICurrentUserService _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeRepository _employeeRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="SelfServiceEmployeeResolver"/> class.
    /// </summary>
    public SelfServiceEmployeeResolver(ICurrentUserService currentUser, IUserRepository userRepository, IEmployeeRepository employeeRepository)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
    }

    /// <summary>
    /// Returns the linked employee, or the reason there is none.
    /// </summary>
    public async Task<(Employee? Employee, ResponseMessage? Error)> ResolveAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null)
        {
            return (null, ResponseMessage.UserContextUnavailable);
        }

        var user = await _userRepository.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken);
        if (user == null)
        {
            return (null, ResponseMessage.UserNotFound);
        }

        var employee = await _employeeRepository.GetByUserIdAsync(user.Id, cancellationToken);
        return employee == null ? (null, ResponseMessage.NoEmployeeLinkedToUser) : (employee, null);
    }

    /// <summary>
    /// Returns the signed-in user's internal id, or 0.
    /// </summary>
    public async Task<int> CurrentUserIdAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null)
        {
            return 0;
        }

        var user = await _userRepository.GetByUuidAsync(_currentUser.UserId.Value, cancellationToken);
        return user?.Id ?? 0;
    }
}
