namespace Workora.Application.Features.Announcements.Common;

/// <summary>What an announcement says, who sees it and when: the fields every post and change carries.</summary>
public interface IAnnouncementFields
{
    /// <summary>The title, 2 to 150 characters.</summary>
    string Title { get; }

    /// <summary>The text, plain, 1 to 2000 characters.</summary>
    string Body { get; }

    /// <summary>The branch it is for; null means the whole company.</summary>
    Guid? BranchId { get; }

    /// <summary>The first day it is shown.</summary>
    DateOnly StartsOn { get; }

    /// <summary>The last day it is shown; null means no end.</summary>
    DateOnly? EndsOn { get; }

    /// <summary>Whether it is shown first.</summary>
    bool IsPinned { get; }
}
