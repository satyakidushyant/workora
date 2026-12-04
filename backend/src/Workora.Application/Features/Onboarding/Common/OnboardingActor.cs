using Workora.Application.Features.Onboarding.DTOs;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Onboarding.Common;

/// <summary>The signed-in user as far as onboarding goes.</summary>
/// <param name="EmployeeId">Their employee record, if any.</param>
/// <param name="Name">Their name, recorded on the items they close.</param>
/// <param name="CanView">Holds onboarding.view: sees every onboarding of the company.</param>
/// <param name="CanManage">Holds onboarding.manage: sets up the checklist, starts onboardings and checks documents.</param>
public record OnboardingActor(int? EmployeeId, string Name, bool CanView, bool CanManage)
{
    /// <summary>Sees every onboarding of the company.</summary>
    public bool SeesAll => CanView || CanManage;

    /// <summary>The onboarding is their own.</summary>
    public bool IsSelf(Domain.Entities.Onboarding o) => EmployeeId.HasValue && o.EmployeeId == EmployeeId;

    /// <summary>They manage the new joiner (the employee must be loaded).</summary>
    public bool IsManagerOf(Employee e) => EmployeeId.HasValue && e.ManagerId == EmployeeId;

    /// <summary>May open the onboarding: HR, the joiner, or their manager.</summary>
    public bool CanSee(Domain.Entities.Onboarding o) => SeesAll || IsSelf(o) || IsManagerOf(o.Employee);

    /// <summary>Allowed changes to an onboarding.</summary>
    public OnboardingActionsDto Actions(Domain.Entities.Onboarding o) => new(
        Cancel: CanManage && o.Status == OnboardingStatus.InProgress,
        AddItem: CanManage && o.IsOpen);

    /// <summary>Allowed changes to one item of an onboarding.</summary>
    public OnboardingItemActionsDto Actions(Domain.Entities.Onboarding o, OnboardingItem i)
    {
        var open = o.IsOpen && !i.IsClosed;
        var isDocument = i.DocumentType != null;
        var self = IsSelf(o) && i.Owner == OnboardingOwner.Employee;
        var manager = IsManagerOf(o.Employee) && i.Owner == OnboardingOwner.Manager;
        return new OnboardingItemActionsDto(
            Upload: open && isDocument && (CanManage || self),
            Complete: open && (CanManage || (!isDocument && (self || manager))),
            SendBack: CanManage && o.IsOpen && i.Status == OnboardingItemStatus.Submitted,
            Waive: CanManage && open && !i.IsMandatory,
            Reopen: CanManage && o.IsOpen && i.IsClosed,
            Download: i.HasFile && (SeesAll || IsSelf(o)));
    }
}
