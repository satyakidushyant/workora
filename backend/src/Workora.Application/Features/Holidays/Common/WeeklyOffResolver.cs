using Workora.Application.Features.Holidays.DTOs;
using Workora.Application.Features.Leave.Common;
using Workora.Domain.Entities;
using Workora.Domain.Interfaces;
using Workora.Shared.Constants.Domain;

namespace Workora.Application.Features.Holidays.Common;

/// <summary>
/// Which weekly days off apply: the branch's policy if it has one, otherwise the company's.
/// </summary>
public static class WeeklyOffResolver
{
    /// <summary>
    /// The weekly days off for a branch of a company (the company's own when no branch is given).
    /// </summary>
    /// <returns>The days off and the policy's name (null for the company's).</returns>
    public static async Task<(WeeklyOff WeeklyOff, string? PolicyName)> ResolveAsync(
        IGenericRepository<SystemSetting> settings,
        IWeeklyOffPolicyRepository policies,
        int companyId,
        int? branchId,
        CancellationToken cancellationToken)
    {
        if (branchId.HasValue)
        {
            var policy = await policies.GetForBranchAsync(branchId.Value, cancellationToken);
            if (policy != null && policy.CompanyId == companyId)
            {
                return (WeeklyOff.Parse(policy.Days), policy.Name);
            }
        }

        var setting = await settings.GetFirstOrDefaultAsync(s => s.CompanyId == companyId && s.Key == HolidayLimits.WeeklyOffSettingKey, cancellationToken);
        return (WeeklyOff.Parse(setting?.Value), null);
    }

    /// <summary>The DTO for resolved days off.</summary>
    public static WeeklyOffDto ToDto((WeeklyOff WeeklyOff, string? PolicyName) resolved) =>
        new(resolved.WeeklyOff.Days, resolved.WeeklyOff.AlternateSaturdays, resolved.PolicyName);
}
