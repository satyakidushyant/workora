namespace Workora.Application.Features.SuperAdmin.DTOs;

/// <summary>
/// The platform dashboard (FR-02.10, FR-AC.11): organizations, revenue, seats, module usage and delivery health.
/// </summary>
public class SuperAdminMetricsDto
{
    /// <summary>Gets or sets every organization ever registered, cancelled ones included.</summary>
    public int TotalOrganizations { get; set; }

    /// <summary>Gets or sets organizations that can use Workora: on trial, active or past due.</summary>
    public int ActiveOrganizations { get; set; }

    /// <summary>Gets or sets suspended organizations.</summary>
    public int SuspendedOrganizations { get; set; }

    /// <summary>Gets or sets active sign-in accounts of organizations.</summary>
    public int TotalSystemUsers { get; set; }

    /// <summary>Gets or sets Workora staff accounts that are active.</summary>
    public int PlatformStaff { get; set; }

    /// <summary>Gets or sets employees that take a seat, across live organizations.</summary>
    public int TotalEmployees { get; set; }

    /// <summary>Gets or sets plans that can be given to organizations.</summary>
    public int ActiveSubscriptionPlans { get; set; }

    /// <summary>Gets or sets the number of organizations in each status, in lifecycle order.</summary>
    public List<StatusCountDto> OrganizationsByStatus { get; set; } = new();

    /// <summary>Gets or sets organizations on a paid, active subscription.</summary>
    public int PayingOrganizations { get; set; }

    /// <summary>Gets or sets organizations on a trial.</summary>
    public int TrialOrganizations { get; set; }

    /// <summary>Gets or sets monthly recurring revenue: the monthly price of every active paid subscription (yearly ÷ 12).</summary>
    public decimal MonthlyRecurringRevenue { get; set; }

    /// <summary>Gets or sets the employee seats of live organizations' subscriptions.</summary>
    public int SeatsSold { get; set; }

    /// <summary>Gets or sets the seats taken by employees in those organizations.</summary>
    public int SeatsUsed { get; set; }

    /// <summary>Gets or sets organizations, revenue and seats per plan.</summary>
    public List<PlanMetricsDto> Plans { get; set; } = new();

    /// <summary>Gets or sets how many live organizations have each module, most used first.</summary>
    public List<ModuleUsageDto> ModuleUsage { get; set; } = new();

    /// <summary>Gets or sets email and SMS delivery health.</summary>
    public PlatformHealthDto Health { get; set; } = new();
}

/// <summary>How many organizations are in one status.</summary>
public sealed record StatusCountDto(string Status, int Count);

/// <summary>Organizations, monthly revenue and seats on one plan.</summary>
public sealed record PlanMetricsDto(string PlanName, int Organizations, decimal MonthlyRecurringRevenue, int SeatsSold, int SeatsUsed);

/// <summary>How many live organizations have a module.</summary>
public sealed record ModuleUsageDto(string ModuleCode, int Organizations);

/// <summary>Email and SMS delivery queues.</summary>
public sealed class PlatformHealthDto
{
    /// <summary>Gets or sets emails waiting to be sent.</summary>
    public int EmailsPending { get; set; }

    /// <summary>Gets or sets emails that failed in the last 7 days.</summary>
    public int EmailsFailed { get; set; }

    /// <summary>Gets or sets text messages waiting to be sent.</summary>
    public int SmsPending { get; set; }

    /// <summary>Gets or sets text messages that failed in the last 7 days.</summary>
    public int SmsFailed { get; set; }

    /// <summary>Gets or sets how many minutes the oldest waiting email has waited, if any.</summary>
    public int? OldestPendingEmailMinutes { get; set; }

    /// <summary>Gets or sets whether delivery looks healthy: nothing failed and nothing has waited over 15 minutes.</summary>
    public bool IsHealthy { get; set; }
}
