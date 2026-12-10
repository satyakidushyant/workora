using Workora.Domain.Enums;

namespace Workora.Application.Features.SuperAdmin.DTOs;

/// <summary>The raw figures the platform dashboard is worked out from (FR-02.10, FR-AC.11).</summary>
/// <param name="Tenants">Every organization with its status.</param>
/// <param name="Subscriptions">The current subscription of each organization that has one.</param>
/// <param name="PlanModules">The modules of each plan, by plan id.</param>
/// <param name="Overrides">Per-organization module overrides.</param>
/// <param name="SeatsUsed">Employees that take a seat, by organization id.</param>
/// <param name="OrganizationUsers">Active sign-in accounts of organizations.</param>
/// <param name="PlatformStaff">Active Workora staff accounts.</param>
/// <param name="ActivePlans">Plans that can be given to organizations.</param>
/// <param name="Outbox">Email and SMS delivery queues.</param>
public sealed record PlatformMetricsData(
    IReadOnlyList<PlatformTenantRow> Tenants,
    IReadOnlyList<PlatformSubscriptionRow> Subscriptions,
    IReadOnlyDictionary<int, IReadOnlyList<string>> PlanModules,
    IReadOnlyList<PlatformOverrideRow> Overrides,
    IReadOnlyDictionary<int, int> SeatsUsed,
    int OrganizationUsers,
    int PlatformStaff,
    int ActivePlans,
    PlatformOutboxCounts Outbox);

/// <summary>An organization and its status.</summary>
public sealed record PlatformTenantRow(int TenantId, TenantStatus Status);

/// <summary>An organization's current subscription with its plan's price.</summary>
public sealed record PlatformSubscriptionRow(
    int TenantId, SubscriptionStatus Status, int PlanId, string PlanName, decimal Price, SubscriptionBillingCycle BillingCycle, int SeatLimit);

/// <summary>A module switched on or off for one organization.</summary>
public sealed record PlatformOverrideRow(int TenantId, string ModuleCode, bool IsEnabled);

/// <summary>Email and SMS waiting to be sent, failed in the last week, and the age of the oldest waiting email.</summary>
public sealed record PlatformOutboxCounts(int EmailsPending, int EmailsFailed, int SmsPending, int SmsFailed, DateTimeOffset? OldestPendingEmail);
