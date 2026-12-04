using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Holidays.DTOs;

/// <summary>One holiday; no branch means the whole company.</summary>
public record HolidayDto(int Id, string Name, DateOnly Date, HolidayType Type, int? BranchId, string? BranchName, string? Description)
{
    /// <summary>Builds the DTO from the entity (with its branch loaded).</summary>
    public static HolidayDto From(Holiday h) => new(h.Id, h.Name, h.Date, h.Type, h.BranchId, h.Branch?.Name, h.Description);
}
