using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Holidays.DTOs;

/// <summary>One holiday; no branch means the whole company.</summary>
public record HolidayDto(Guid Id, string Name, DateOnly Date, HolidayType Type, Guid? BranchId, string? BranchName, string? Description)
{
    /// <summary>Builds the DTO from the entity (with its branch loaded).</summary>
    public static HolidayDto From(Holiday h) => new(h.Uuid, h.Name, h.Date, h.Type, h.Branch?.Uuid, h.Branch?.Name, h.Description);
}
