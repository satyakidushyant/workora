using Workora.Domain.Common;
using Workora.Domain.Enums;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A tenant's subscription to a plan. Exactly one row per tenant has <see cref="IsCurrent"/> set.
/// Seat and company limits are copied from the plan and may be raised per tenant.
/// </summary>
public class TenantSubscription : TenantAuditableEntity
{
    /// <summary>Default number of grace days after a missed renewal.</summary>
    public const int DefaultGraceDays = 7;

    /// <summary>Gets the plan id.</summary>
    public int PlanId { get; private set; }

    /// <summary>Gets the plan.</summary>
    public SubscriptionPlan Plan { get; private set; } = null!;

    /// <summary>Gets the status.</summary>
    public SubscriptionStatus Status { get; private set; }

    /// <summary>Gets the first day of the subscription.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Gets the last day of the trial or paid period; <c>null</c> means open-ended.</summary>
    public DateOnly? EndDate { get; private set; }

    /// <summary>Gets the last day of the grace period after a missed renewal.</summary>
    public DateOnly? GraceUntil { get; private set; }

    /// <summary>Gets the maximum number of active employees across all companies of the tenant.</summary>
    public int SeatLimit { get; private set; }

    /// <summary>Gets the maximum number of companies of the tenant.</summary>
    public int CompanyLimit { get; private set; }

    /// <summary>Gets a value indicating whether this is the tenant's current subscription.</summary>
    public bool IsCurrent { get; private set; }

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private TenantSubscription() { }

    /// <summary>Starts a trial on <paramref name="plan"/>; the trial lasts <c>plan.TrialDays</c> days.</summary>
    public static TenantSubscription StartTrial(SubscriptionPlan plan, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new TenantSubscription
        {
            PlanId = plan.Id,
            Plan = plan,
            Status = SubscriptionStatus.Trial,
            StartDate = today,
            EndDate = today.AddDays(Math.Max(1, plan.TrialDays)),
            SeatLimit = plan.MaxEmployees,
            CompanyLimit = plan.MaxCompanies,
            IsCurrent = true
        };
    }

    /// <summary>Starts a paid subscription on <paramref name="plan"/>.</summary>
    public static TenantSubscription StartPaid(SubscriptionPlan plan, DateOnly startDate, DateOnly? endDate, int? seatLimit = null, int? companyLimit = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var subscription = new TenantSubscription
        {
            PlanId = plan.Id,
            Plan = plan,
            Status = SubscriptionStatus.Active,
            StartDate = startDate,
            IsCurrent = true
        };
        subscription.SetTerms(endDate, seatLimit ?? plan.MaxEmployees, companyLimit ?? plan.MaxCompanies);
        return subscription;
    }

    /// <summary>Changes the end date and limits of the current period.</summary>
    public void SetTerms(DateOnly? endDate, int seatLimit, int companyLimit)
    {
        if (endDate.HasValue && endDate.Value < StartDate)
        {
            throw new ArgumentException(TenancyMessages.EndDateCannotBeBeforeStart, nameof(endDate));
        }

        EndDate = endDate;
        SeatLimit = Math.Max(1, seatLimit);
        CompanyLimit = Math.Max(1, companyLimit);
    }

    /// <summary>Records a payment: the subscription becomes Active again for the given period.</summary>
    public void MarkPaid(DateOnly? endDate)
    {
        Status = SubscriptionStatus.Active;
        GraceUntil = null;
        EndDate = endDate;
    }

    /// <summary>Closes this subscription because another one replaces it.</summary>
    public void Close() => IsCurrent = false;

    /// <summary>Cancels the subscription.</summary>
    public void Cancel() => Status = SubscriptionStatus.Cancelled;

    /// <summary>
    /// Works out (and applies to this subscription) the lifecycle step that is due on <paramref name="today"/>.
    /// The caller applies the matching change to the tenant.
    /// </summary>
    public SubscriptionTransition Advance(DateOnly today, int graceDays = DefaultGraceDays)
    {
        if (!IsCurrent || EndDate is not { } end || today <= end)
        {
            return SubscriptionTransition.None;
        }

        switch (Status)
        {
            case SubscriptionStatus.Trial:
                Status = SubscriptionStatus.Expired;
                return SubscriptionTransition.Expire;

            case SubscriptionStatus.Active:
                Status = SubscriptionStatus.PastDue;
                GraceUntil = end.AddDays(Math.Max(0, graceDays));
                return today > GraceUntil ? SubscriptionTransition.Suspend : SubscriptionTransition.PastDue;

            case SubscriptionStatus.PastDue when GraceUntil is { } grace && today > grace:
                return SubscriptionTransition.Suspend;

            default:
                return SubscriptionTransition.None;
        }
    }

    /// <summary>
    /// Gets a value indicating whether writes are blocked on <paramref name="today"/>: the trial expired,
    /// or the grace period after a missed renewal is over.
    /// </summary>
    public bool BlocksWrites(DateOnly today) =>
        Status == SubscriptionStatus.Expired ||
        (Status == SubscriptionStatus.PastDue && GraceUntil is { } grace && today > grace);
}
