namespace Workora.Application.Features.Holidays.DTOs;

/// <summary>
/// A weekly-off policy and the branches that follow it.
/// </summary>
/// <param name="Id">The policy.</param>
/// <param name="Name">The policy's name.</param>
/// <param name="Days">The days off every week (0 Sunday to 6 Saturday).</param>
/// <param name="AlternateSaturdays">Whether the 2nd and 4th Saturday are off too.</param>
/// <param name="Branches">The branches assigned, by name.</param>
public record WeeklyOffPolicyDto(
    Guid Id,
    string Name,
    IReadOnlyList<DayOfWeek> Days,
    bool AlternateSaturdays,
    IReadOnlyList<WeeklyOffPolicyBranchDto> Branches);

/// <summary>
/// A branch that follows a policy.
/// </summary>
/// <param name="Id">The branch.</param>
/// <param name="Name">The branch's name.</param>
public record WeeklyOffPolicyBranchDto(Guid Id, string Name);

/// <summary>
/// The company's weekly days off and its policies for branches.
/// </summary>
/// <param name="CompanyDefault">The days off of branches without a policy.</param>
/// <param name="Policies">The policies by name.</param>
public record WeeklyOffPoliciesDto(WeeklyOffDto CompanyDefault, IReadOnlyList<WeeklyOffPolicyDto> Policies);
