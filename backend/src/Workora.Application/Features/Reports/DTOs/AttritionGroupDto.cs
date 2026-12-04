namespace Workora.Application.Features.Reports.DTOs;

/// <summary>Attrition of one department or company over the year.</summary>
public sealed record AttritionGroupDto(string Label, int Opening, int Closing, int Leavers, decimal Rate);
