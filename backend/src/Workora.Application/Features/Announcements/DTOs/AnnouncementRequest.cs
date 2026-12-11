namespace Workora.Application.Features.Announcements.DTOs;

/// <summary>Body for posting or changing an announcement.</summary>
/// <param name="Title">The title, 2 to 150 characters.</param>
/// <param name="Body">The text, plain, 1 to 2000 characters.</param>
/// <param name="BranchId">The branch, or null for the whole company.</param>
/// <param name="StartsOn">The first day it is shown.</param>
/// <param name="EndsOn">The last day it is shown, or null for no end; not before <paramref name="StartsOn"/>.</param>
/// <param name="IsPinned">Whether it is shown first.</param>
public sealed record AnnouncementRequest(string Title, string Body, Guid? BranchId, DateOnly StartsOn, DateOnly? EndsOn, bool IsPinned);
