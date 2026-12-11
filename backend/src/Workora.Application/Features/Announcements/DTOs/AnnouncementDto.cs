using Workora.Domain.Entities;

namespace Workora.Application.Features.Announcements.DTOs;

/// <summary>A company announcement.</summary>
/// <param name="Uuid">The announcement's id in links.</param>
/// <param name="Title">The title.</param>
/// <param name="Body">The text, plain.</param>
/// <param name="BranchId">The branch it is for; null means the whole company.</param>
/// <param name="BranchName">The branch's name.</param>
/// <param name="StartsOn">The first day it is shown.</param>
/// <param name="EndsOn">The last day it is shown; null means no end.</param>
/// <param name="IsPinned">Whether it is shown first.</param>
/// <param name="IsCurrent">Whether it is shown today (by date; the branch is not considered).</param>
/// <param name="CreatedAt">When it was posted.</param>
/// <param name="CreatedByName">Who posted it.</param>
public sealed record AnnouncementDto(Guid Uuid, string Title, string Body, Guid? BranchId, string? BranchName, DateOnly StartsOn, DateOnly? EndsOn,
    bool IsPinned, bool IsCurrent, DateTimeOffset CreatedAt, string CreatedByName)
{
    /// <summary>Maps an announcement (with its branch, when loaded).</summary>
    /// <param name="a">The announcement.</param>
    /// <param name="today">Today, to tell whether it is current.</param>
    /// <returns>The DTO.</returns>
    public static AnnouncementDto From(Announcement a, DateOnly today) =>
        new(a.Uuid, a.Title, a.Body, a.Branch?.Uuid, a.Branch?.Name, a.StartsOn, a.EndsOn, a.IsPinned, a.IsCurrentOn(today), a.CreatedAt, a.CreatedByName);
}
