using Workora.Domain.Common;
using Workora.Domain.Exceptions;
using Workora.Shared.Constants.Domain;
using Workora.Shared.Constants.Messages;

namespace Workora.Domain.Entities;

/// <summary>
/// A notice HR posts for the whole company or one branch, shown on the employee dashboard from <see cref="StartsOn"/> until
/// <see cref="EndsOn"/> (or for good when there is no end). Plain text only.
/// </summary>
public class Announcement : TenantAuditableEntity, ICompanyScoped
{
    private Announcement() { }

    /// <summary>The company whose people see it.</summary>
    public int CompanyId { get; private set; }

    /// <summary>The branch it is for; null means the whole company.</summary>
    public int? BranchId { get; private set; }

    /// <summary>The branch it is for.</summary>
    public Branch? Branch { get; private set; }

    /// <summary>The title.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>The text, plain.</summary>
    public string Body { get; private set; } = null!;

    /// <summary>The first day it is shown.</summary>
    public DateOnly StartsOn { get; private set; }

    /// <summary>The last day it is shown; null means it has no end.</summary>
    public DateOnly? EndsOn { get; private set; }

    /// <summary>Whether it is shown before the others.</summary>
    public bool IsPinned { get; private set; }

    /// <summary>The name of the person who posted it, as it was then (the poster may not be an employee).</summary>
    public string CreatedByName { get; private set; } = string.Empty;

    /// <summary>Posts an announcement.</summary>
    /// <param name="companyId">The owning company.</param>
    /// <param name="branchId">The branch, or null for the whole company.</param>
    /// <param name="title">The title.</param>
    /// <param name="body">The text.</param>
    /// <param name="startsOn">The first day it is shown.</param>
    /// <param name="endsOn">The last day it is shown, or null.</param>
    /// <param name="isPinned">Whether it is shown first.</param>
    /// <param name="createdBy">The poster's user uuid, if known.</param>
    /// <param name="createdByName">The poster's name.</param>
    /// <returns>The new announcement.</returns>
    public static Announcement Create(int companyId, int? branchId, string title, string body, DateOnly startsOn, DateOnly? endsOn, bool isPinned,
        Guid? createdBy, string createdByName)
    {
        var name = createdByName?.Trim() ?? string.Empty;
        var announcement = new Announcement
        {
            CompanyId = companyId,
            CreatedBy = createdBy,
            CreatedByName = name.Length > AnnouncementLimits.AuthorNameMaxLength ? name[..AnnouncementLimits.AuthorNameMaxLength] : name,
            IsActive = true
        };
        announcement.Update(branchId, title, body, startsOn, endsOn, isPinned);
        return announcement;
    }

    /// <summary>Changes what the announcement says, who sees it and when.</summary>
    /// <param name="branchId">The branch, or null for the whole company.</param>
    /// <param name="title">The title.</param>
    /// <param name="body">The text.</param>
    /// <param name="startsOn">The first day it is shown.</param>
    /// <param name="endsOn">The last day it is shown, or null.</param>
    /// <param name="isPinned">Whether it is shown first.</param>
    public void Update(int? branchId, string title, string body, DateOnly startsOn, DateOnly? endsOn, bool isPinned)
    {
        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length is < AnnouncementLimits.TitleMinLength or > AnnouncementLimits.TitleMaxLength)
        {
            throw new DomainException(string.Format(AnnouncementMessages.TitleLengthFormat, AnnouncementLimits.TitleMinLength,
                AnnouncementLimits.TitleMaxLength));
        }

        var trimmedBody = body?.Trim() ?? string.Empty;
        if (trimmedBody.Length == 0) throw new DomainException(AnnouncementMessages.BodyRequired);
        if (trimmedBody.Length > AnnouncementLimits.BodyMaxLength)
        {
            throw new DomainException(string.Format(AnnouncementMessages.BodyTooLongFormat, AnnouncementLimits.BodyMaxLength));
        }

        if (endsOn < startsOn) throw new DomainException(AnnouncementMessages.EndsBeforeStart);

        BranchId = branchId;
        Title = trimmedTitle;
        Body = trimmedBody;
        StartsOn = startsOn;
        EndsOn = endsOn;
        IsPinned = isPinned;
    }

    /// <summary>Whether it is shown on <paramref name="today"/>: on or after the start day and not after the end day.</summary>
    /// <param name="today">The day.</param>
    /// <returns>True when it is current.</returns>
    public bool IsCurrentOn(DateOnly today) => StartsOn <= today && (EndsOn == null || EndsOn >= today);

    /// <summary>
    /// The announcements current on <paramref name="today"/> for someone of <paramref name="branchId"/> (null: only company-wide ones),
    /// pinned first, then the latest start first. The repository runs this in the database; tests run it on a list.
    /// </summary>
    /// <param name="source">The company's announcements.</param>
    /// <param name="today">The day.</param>
    /// <param name="branchId">The person's branch, or null.</param>
    /// <returns>The current ones, in the order they are shown.</returns>
    public static IQueryable<Announcement> CurrentFor(IQueryable<Announcement> source, DateOnly today, int? branchId) =>
        source
            .Where(a => a.StartsOn <= today && (a.EndsOn == null || a.EndsOn >= today)
                && (a.BranchId == null || (branchId != null && a.BranchId == branchId)))
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.StartsOn)
            .ThenByDescending(a => a.Id);

    /// <summary>Soft-deletes the announcement.</summary>
    /// <param name="at">When.</param>
    /// <param name="by">Who, if known.</param>
    public void Delete(DateTimeOffset at, Guid? by)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAt = at;
        DeletedBy = by;
    }
}
