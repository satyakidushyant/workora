namespace Workora.Application.Features.Holidays.DTOs;

/// <summary>The company's weekly days off (0 Sunday to 6 Saturday) and whether the 2nd and 4th Saturdays are off.</summary>
public record WeeklyOffDto(IReadOnlyList<DayOfWeek> Days, bool AlternateSaturdays, string? PolicyName = null);
