using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Domain.Interfaces;

/// <summary>A role that may sign a payroll approval level: it grants <c>payroll.approve</c>.</summary>
public sealed record PayrollApproverRole(int Id, string Name);

/// <summary>A step of a run's approval history with the name of the person who took it.</summary>
public sealed record PayrollRunApprovalRow(int Round, PayrollApprovalAction Action, int Level, string LevelName, int RoleId, int UserId,
    string UserName, DateTimeOffset ActedAt, string? Comment);

/// <summary>The payroll approval chain of companies and the steps taken on runs (FR-28.3).</summary>
public interface IPayrollApprovalRepository
{
    /// <summary>The company's levels in order.</summary>
    Task<List<PayrollApprovalLevel>> LevelsAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>Makes the company's chain these levels in this order, changing the levels it has in place.</summary>
    Task ReplaceLevelsAsync(int companyId, IReadOnlyList<(string Name, int RoleId)> levels, CancellationToken cancellationToken = default);

    /// <summary>The roles of the tenant (and the built-in ones) that grant <paramref name="permission"/>, platform roles excluded.</summary>
    Task<List<PayrollApproverRole>> RolesWithPermissionAsync(string permission, CancellationToken cancellationToken = default);

    /// <summary>The names of these roles.</summary>
    Task<Dictionary<int, string>> RoleNamesAsync(IReadOnlyCollection<int> roleIds, CancellationToken cancellationToken = default);

    /// <summary>The roles of a user.</summary>
    Task<List<int>> RoleIdsOfUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Every step taken on the run, oldest first.</summary>
    Task<List<PayrollRunApprovalRow>> HistoryAsync(int payrollRunId, CancellationToken cancellationToken = default);

    /// <summary>Adds a step.</summary>
    Task AddAsync(PayrollRunApproval approval, CancellationToken cancellationToken = default);

    /// <summary>Whether any company's chain uses the role.</summary>
    Task<bool> IsRoleUsedAsync(int roleId, CancellationToken cancellationToken = default);
}
