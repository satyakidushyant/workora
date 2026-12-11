using FluentAssertions;
using Workora.Domain.Entities;

namespace Workora.Application.UnitTests.Features.Announcements;

/// <summary>Which announcements are current for whom, and in what order (the same query the repository runs).</summary>
public class AnnouncementCurrentTests
{
    private const int Pune = 3;
    private const int Mumbai = 4;
    private static readonly DateOnly Today = new(2026, 12, 11);

    private static Announcement Make(string title, int? branchId, DateOnly startsOn, DateOnly? endsOn = null, bool pinned = false) =>
        Announcement.Create(1, branchId, title, "Text", startsOn, endsOn, pinned, null, "HR");

    private static List<string> Current(IEnumerable<Announcement> all, int? branchId) =>
        Announcement.CurrentFor(all.AsQueryable(), Today, branchId).Select(a => a.Title).ToList();

    [Fact]
    public void Shown_from_the_start_day_to_the_end_day_or_for_good()
    {
        var all = new[]
        {
            Make("starts today", null, Today),
            Make("starts tomorrow", null, Today.AddDays(1)),
            Make("ended yesterday", null, Today.AddDays(-10), Today.AddDays(-1)),
            Make("ends today", null, Today.AddDays(-5), Today),
            Make("no end", null, Today.AddDays(-100))
        };

        Current(all, null).Should().BeEquivalentTo("starts today", "ends today", "no end");
        all[2].IsCurrentOn(Today).Should().BeFalse();
        all[3].IsCurrentOn(Today).Should().BeTrue();
    }

    [Fact]
    public void A_branch_announcement_is_only_for_that_branch_and_people_without_a_branch_see_company_wide_ones()
    {
        var all = new[]
        {
            Make("everyone", null, Today),
            Make("pune", Pune, Today),
            Make("mumbai", Mumbai, Today)
        };

        Current(all, Pune).Should().BeEquivalentTo("everyone", "pune");
        Current(all, Mumbai).Should().BeEquivalentTo("everyone", "mumbai");
        Current(all, null).Should().Equal("everyone");
    }

    [Fact]
    public void Pinned_ones_come_first_then_the_latest_start()
    {
        var all = new[]
        {
            Make("old", null, Today.AddDays(-20)),
            Make("new", null, Today.AddDays(-1)),
            Make("pinned old", null, Today.AddDays(-30), pinned: true),
            Make("newest", Pune, Today)
        };

        Current(all, Pune).Should().Equal("pinned old", "newest", "new", "old");
    }
}
