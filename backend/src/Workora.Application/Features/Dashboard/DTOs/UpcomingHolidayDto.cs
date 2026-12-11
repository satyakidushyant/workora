using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Dashboard.DTOs;

/// <summary>A coming holiday of the caller's branch or the whole company.</summary>
/// <param name="Date">The day.</param>
/// <param name="Name">The holiday.</param>
/// <param name="Type">Public, optional or company holiday (as the holidays module sends it).</param>
/// <param name="DayOfWeek">The weekday's English name, such as "Friday".</param>
public sealed record UpcomingHolidayDto(DateOnly Date, string Name, HolidayType Type, string DayOfWeek)
{
    /// <summary>Maps a holiday.</summary>
    /// <param name="h">The holiday.</param>
    /// <returns>The DTO.</returns>
    public static UpcomingHolidayDto From(Holiday h) => new(h.Date, h.Name, h.Type, h.Date.DayOfWeek.ToString());
}
