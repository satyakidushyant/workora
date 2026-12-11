using Workora.Domain.Enums;

namespace Workora.Application.Features.Holidays.Common;

/// <summary>What a holiday is: the fields every add, change and import carries.</summary>
public interface IHolidayFields
{
    /// <summary>Holiday name.</summary>
    string Name { get; }

    /// <summary>The day.</summary>
    DateOnly Date { get; }

    /// <summary>Public, optional or company holiday.</summary>
    HolidayType Type { get; }

    /// <summary>The branch it is for; empty means the whole company.</summary>
    Guid? BranchId { get; }

    /// <summary>Optional note.</summary>
    string? Description { get; }
}
