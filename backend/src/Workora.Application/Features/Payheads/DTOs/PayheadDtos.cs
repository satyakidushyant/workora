using Workora.Application.Features.Payheads.Common;
using Workora.Domain.Entities;
using Workora.Domain.Enums;

namespace Workora.Application.Features.Payheads.DTOs;

/// <summary>A payhead with how many salary structures use it and what the caller may do.</summary>
public sealed record PayheadDto(Guid Id, string Code, string Name, ComponentType Type, PayheadCategory Category, CalculationType CalculationType,
    decimal DefaultValue, bool IsTaxable, bool IsActive, bool IsStatutory, int UsedIn, bool CanChangeCode, bool CanDelete, string? Formula,
    bool IsPfWage, bool IsEsiWage)
{
    /// <summary>Maps a payhead.</summary>
    public static PayheadDto From(Payhead p, int usedIn, bool canManage) =>
        new(p.Uuid, p.Code, p.Name, p.Type, p.Category, p.CalculationType, p.DefaultValue, p.IsTaxable, p.IsActive, PayheadRules.IsStatutory(p.Code),
            usedIn, canManage && usedIn == 0, canManage && usedIn == 0, p.Formula, p.IsPfWage, p.IsEsiWage);
}

/// <summary>The active company's payheads, earnings first, with the number of usual payheads not added yet.</summary>
public sealed record PayheadListDto(IReadOnlyList<PayheadDto> Items, bool CanManage, int MissingDefaults);
