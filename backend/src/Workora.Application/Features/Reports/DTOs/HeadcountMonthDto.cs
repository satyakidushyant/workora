namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Headcount at the end of a month (today for this month), with the month's joiners and leavers.</summary>
public sealed record HeadcountMonthDto(int Year, int Month, int Headcount, int Joiners, int Leavers);
