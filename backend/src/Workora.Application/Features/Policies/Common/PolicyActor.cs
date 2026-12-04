using Workora.Application.Features.Policies.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Policies.Common;

/// <summary>The signed-in user as far as policies go.</summary>
/// <param name="EmployeeId">Their employee record, if any: only employees acknowledge.</param>
/// <param name="Name">Their name, recorded on publications.</param>
/// <param name="CanView">Holds policies.view: reads published policies.</param>
/// <param name="CanManage">Holds policies.manage: drafts, publishes and archives policies and sees who acknowledged.</param>
public record PolicyActor(int? EmployeeId, string Name, bool CanView, bool CanManage)
{
    /// <summary>May read the policy: HR any; others published ones.</summary>
    public bool CanSee(Policy p) => CanManage || (CanView && p.Status == PolicyStatus.Published);

    /// <summary>Allowed changes. <paramref name="acknowledgedCurrent"/>: the caller acknowledged the current version.</summary>
    public PolicyActionsDto Actions(Policy p, bool acknowledgedCurrent)
    {
        var hasDraft = p.Draft != null;
        var live = p.Status != PolicyStatus.Archived;
        return new PolicyActionsDto(
            Edit: CanManage && live,
            EditDraft: CanManage && live && hasDraft,
            NewVersion: CanManage && p.Status == PolicyStatus.Published && !hasDraft,
            DiscardDraft: CanManage && hasDraft && p.CurrentVersionNumber > 0,
            Publish: CanManage && live && hasDraft,
            Archive: CanManage && p.Status == PolicyStatus.Published,
            Restore: CanManage && p.Status == PolicyStatus.Archived,
            Delete: CanManage && p.Status == PolicyStatus.Draft,
            Acknowledge: EmployeeId.HasValue && p.Status == PolicyStatus.Published && p.RequiresAcknowledgment && !acknowledgedCurrent);
    }
}
