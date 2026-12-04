namespace Workora.Application.Features.Reports.DTOs;

/// <summary>One month of the attrition report; <paramref name="Rate"/> is leavers over average headcount, in per cent.</summary>
public sealed record AttritionMonthDto(int Month, int Opening, int Joiners, int Leavers, int Closing, decimal Rate);
